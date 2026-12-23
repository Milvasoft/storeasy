using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions.Localization;
using Storeasy.Application.Dtos.EasDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Eas;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Application.Utils.Models;
using Storeasy.Domain.Eas;
using Storeasy.Domain.Enums;
using System.Globalization;

namespace Storeasy.Infrastructure.Eas;

/// <summary>
/// <see cref="IEasUsageService"/>: Expo's usage numbers read by <see cref="IExpoApi.GetBuildUsageAsync"/> and judged by
/// <see cref="EasUsageRules"/>.
/// </summary>
/// <param name="settingRepository"></param>
/// <param name="linkRepository"></param>
/// <param name="buildRepository"></param>
/// <param name="secrets"></param>
/// <param name="expo"></param>
/// <param name="cache"></param>
/// <param name="auditTrail"></param>
/// <param name="localizer"></param>
/// <param name="options"></param>
/// <param name="timeProvider"></param>
public sealed class EasUsageService(IStoreasyRepositoryBase<EasSetting> settingRepository,
                                    IStoreasyRepositoryBase<EasProjectLink> linkRepository,
                                    IStoreasyRepositoryBase<EasBuild> buildRepository,
                                    EasSecretReader secrets,
                                    IExpoApi expo,
                                    EasUsageCache cache,
                                    IAuditTrail auditTrail,
                                    IMilvaLocalizer localizer,
                                    EasOptions options,
                                    TimeProvider timeProvider) : IEasUsageService
{
    // Builds older than a billing period cannot be missing from its usage.
    private const int _pendingDays = 31;

    private readonly IStoreasyRepositoryBase<EasSetting> _settingRepository = settingRepository;
    private readonly IStoreasyRepositoryBase<EasProjectLink> _linkRepository = linkRepository;
    private readonly IStoreasyRepositoryBase<EasBuild> _buildRepository = buildRepository;
    private readonly EasSecretReader _secrets = secrets;
    private readonly IExpoApi _expo = expo;
    private readonly EasUsageCache _cache = cache;
    private readonly IAuditTrail _auditTrail = auditTrail;
    private readonly IMilvaLocalizer _localizer = localizer;
    private readonly EasOptions _options = options;
    private readonly TimeProvider _timeProvider = timeProvider;

    /// <inheritdoc/>
    public async Task<Response<EasUsageDto>> GetAsync(int organizationId, int appId, bool refresh, CancellationToken cancellationToken)
    {
        var link = await _linkRepository.GetFirstOrDefaultAsync(l => l.AppId == appId && l.OrganizationId == organizationId,
                                                                projection: l => new EasProjectLink { ProjectId = l.ProjectId, AccountName = l.AccountName },
                                                                cancellationToken: cancellationToken);

        if (link == null)
            return Response<EasUsageDto>.Error(null, MessageKey.EasProjectNotLinked);

        var token = await _secrets.OpenExpoAsync(organizationId, cancellationToken);

        if (token == null)
            return Response<EasUsageDto>.Error(null, MessageKey.ExpoConnectionMissing);

        var dto = await ReadAsync(organizationId, link, token, refresh, cancellationToken);

        dto.BlockPaidBuilds = (await GetSettingsAsync(organizationId, cancellationToken)).BlockPaidBuilds;
        dto.BillingUrl = EasUsageRules.BillingUrl(_options.WebsiteUrl, dto.AccountName ?? link.AccountName);

        if (dto.State == EasUsageState.Unknown)
            dto.Note ??= _localizer[MessageKey.EasUsageNoLimit];

        return Response<EasUsageDto>.Success(dto);
    }

    /// <inheritdoc/>
    public async Task<EasSettingsDto> GetSettingsAsync(int organizationId, CancellationToken cancellationToken)
    {
        var setting = await _settingRepository.GetFirstOrDefaultAsync(s => s.OrganizationId == organizationId, projection: s => new EasSetting { Id = s.Id, BlockPaidBuilds = s.BlockPaidBuilds }, cancellationToken: cancellationToken);

        return new EasSettingsDto { BlockPaidBuilds = setting?.BlockPaidBuilds ?? true };
    }

    /// <inheritdoc/>
    public async Task<Response<EasSettingsDto>> SaveSettingsAsync(int organizationId, bool blockPaidBuilds, CancellationToken cancellationToken)
    {
        var setting = await _settingRepository.GetFirstOrDefaultAsync(s => s.OrganizationId == organizationId, cancellationToken: cancellationToken) ?? new EasSetting { OrganizationId = organizationId };

        setting.BlockPaidBuilds = blockPaidBuilds;

        if (setting.Id == 0)
            await _settingRepository.AddAsync(setting, cancellationToken);
        else
            await _settingRepository.UpdateAsync(setting, cancellationToken);

        await _auditTrail.WriteAsync(organizationId, AuditAction.EasSettingsSaved, organizationId.ToString(CultureInfo.InvariantCulture), blockPaidBuilds ? "EAS builds that would be charged are blocked." : "EAS builds that would be charged are allowed.", details: new { BlockPaidBuilds = blockPaidBuilds }, cancellationToken: cancellationToken);

        return Response<EasSettingsDto>.Success(new EasSettingsDto { BlockPaidBuilds = blockPaidBuilds });
    }

    private async Task<EasUsageDto> ReadAsync(int organizationId, EasProjectLink link, string token, bool refresh, CancellationToken cancellationToken)
    {
        var known = refresh ? null : _cache.Get(organizationId, link.ProjectId);
        var usage = known?.Usage;
        var readDate = known?.ReadDate;

        if (usage == null)
        {
            try
            {
                usage = await _expo.GetBuildUsageAsync(token, link.ProjectId, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
            }
            catch (StoreCallException ex)
            {
                return EasUsageRules.Unknown(link.AccountName, SecretRedactor.RedactAndTrim(ex.Message, EasBuild.ErrorMaxLength));
            }

            if (usage == null)
                return EasUsageRules.Unknown(link.AccountName, _localizer[MessageKey.EasProjectNotFound]);

            readDate = _cache.Set(organizationId, link.ProjectId, usage);
        }

        var dto = EasUsageRules.Evaluate(usage, EasUsageRules.Pending(usage, await RecentBuildsAsync(organizationId, link.AccountName, cancellationToken)));

        dto.ReadDate = readDate;

        return dto;
    }

    // Every linked project of the same Expo account shares its included builds.
    private async Task<List<EasUsageBuild>> RecentBuildsAsync(int organizationId, string accountName, CancellationToken cancellationToken)
    {
        var projects = (await _linkRepository.GetAllAsync(l => l.OrganizationId == organizationId && l.AccountName == accountName, projection: l => new EasProjectLink { ProjectId = l.ProjectId }, cancellationToken: cancellationToken))
                       .Select(l => l.ProjectId).ToList();
        var since = _timeProvider.GetUtcNow().UtcDateTime.AddDays(-_pendingDays);

        return [.. (await _buildRepository.GetAllAsync(b => b.OrganizationId == organizationId && projects.Contains(b.ProjectId) && b.StartedDate > since,
                                                       projection: b => new EasBuild { Platform = b.Platform, Status = b.Status, StartedDate = b.StartedDate },
                                                       cancellationToken: cancellationToken))
                   .Select(b => new EasUsageBuild(b.Platform, b.Status, b.StartedDate))];
    }
}
