using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions.Localization;
using Storeasy.Application.Dtos.EasDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Eas;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Application.Utils.Models;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Eas;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Stores;
using System.Security.Cryptography;
using System.Text;

namespace Storeasy.Infrastructure.Eas;

/// <summary>
/// <see cref="IEasPreflightService"/>: reads the app config and eas.json from GitHub, the signing files' dates from Expo and
/// the App ID from App Store Connect, and lets <see cref="EasPreflightRules"/> judge. A dynamic app config
/// (<c>app.config.ts</c>) is never executed.
/// </summary>
/// <param name="linkRepository"></param>
/// <param name="storeAppRepository"></param>
/// <param name="storeConnectionRepository"></param>
/// <param name="secretProtector"></param>
/// <param name="secrets"></param>
/// <param name="expo"></param>
/// <param name="gitHub"></param>
/// <param name="apple"></param>
/// <param name="localizer"></param>
/// <param name="options"></param>
/// <param name="timeProvider"></param>
public sealed class EasPreflightService(IStoreasyRepositoryBase<EasProjectLink> linkRepository,
                                        IStoreasyRepositoryBase<StoreApp> storeAppRepository,
                                        IStoreasyRepositoryBase<StoreConnection> storeConnectionRepository,
                                        ISecretProtector secretProtector,
                                        EasSecretReader secrets,
                                        IExpoApi expo,
                                        IRegistryGitHub gitHub,
                                        IAppleProvisioningGateway apple,
                                        IMilvaLocalizer localizer,
                                        EasOptions options,
                                        TimeProvider timeProvider) : IEasPreflightService
{
    private const string _appleIdentifiersUrl = "https://developer.apple.com/account/resources/identifiers/list";
    private const string _easJson = "eas.json";
    private const string _nativeProject = "ios/Podfile";

    // In the order Expo looks for them; any of the dynamic ones wins over the static files.
    private static readonly string[] _dynamicConfigs = ["app.config.ts", "app.config.mts", "app.config.cts", "app.config.mjs", "app.config.cjs", "app.config.js"];
    private static readonly string[] _staticConfigs = ["app.config.json", "app.json"];

    private readonly IStoreasyRepositoryBase<EasProjectLink> _linkRepository = linkRepository;
    private readonly IStoreasyRepositoryBase<StoreApp> _storeAppRepository = storeAppRepository;
    private readonly IStoreasyRepositoryBase<StoreConnection> _storeConnectionRepository = storeConnectionRepository;
    private readonly ISecretProtector _secretProtector = secretProtector;
    private readonly EasSecretReader _secrets = secrets;
    private readonly IExpoApi _expo = expo;
    private readonly IRegistryGitHub _gitHub = gitHub;
    private readonly IAppleProvisioningGateway _apple = apple;
    private readonly IMilvaLocalizer _localizer = localizer;
    private readonly EasOptions _options = options;
    private readonly TimeProvider _timeProvider = timeProvider;

    /// <inheritdoc/>
    public async Task<Response<EasPreflightDto>> CheckAsync(int organizationId, int appId, string profile, string gitRef, CancellationToken cancellationToken)
    {
        profile = profile?.Trim();
        gitRef = gitRef?.Trim();

        if (!EasRules.IsProfile(profile))
            return Response<EasPreflightDto>.Error(null, MessageKey.EasProfileInvalid);

        if (!string.IsNullOrEmpty(gitRef) && !EasRules.IsGitRef(gitRef))
            return Response<EasPreflightDto>.Error(null, MessageKey.EasGitRefInvalid);

        var link = await _linkRepository.GetFirstOrDefaultAsync(l => l.AppId == appId && l.OrganizationId == organizationId, cancellationToken: cancellationToken);

        if (link == null)
            return Response<EasPreflightDto>.Error(null, MessageKey.EasProjectNotLinked);

        var token = await _secrets.OpenExpoAsync(organizationId, cancellationToken);

        if (token == null)
            return Response<EasPreflightDto>.Error(null, MessageKey.ExpoConnectionMissing);

        var findings = new List<EasFinding>();
        var repository = await ReadRepositoryAsync(organizationId, link, profile, string.IsNullOrEmpty(gitRef) ? link.DefaultBranch : gitRef, findings, cancellationToken);
        var dto = new EasPreflightDto
        {
            Profile = profile,
            Distribution = repository.Profile == null ? null : repository.Profile.Internal ? "internal" : "store",
            EntitlementsSource = repository.ConfigFile,
            CheckedDate = _timeProvider.GetUtcNow().UtcDateTime,
        };

        if (repository.Profile?.Simulator == true)
            return Response<EasPreflightDto>.Success(dto);

        dto.Checked = true;

        if (repository.Profile?.LocalCredentials == true)
            findings.Add(new EasFinding(MessageKey.EasPreflightLocalCredentials, MessageKey.EasPreflightLocalCredentialsFix, false, null, EasFixPlace.Storeasy, []));

        var storeApp = await _storeAppRepository.GetFirstOrDefaultAsync(s => s.AppId == appId && s.OrganizationId == organizationId && s.Store == StoreKind.Apple,
                                                                        projection: s => new StoreApp { BundleId = s.BundleId, StoreConnectionId = s.StoreConnectionId },
                                                                        cancellationToken: cancellationToken);
        var targets = Targets(repository.Config, storeApp?.BundleId, findings);
        var credentials = await ReadCredentialsAsync(token, link.ProjectId, findings, cancellationToken);
        var secret = await OpenAppleAsync(organizationId, storeApp?.StoreConnectionId, cancellationToken);

        if (secret == null)
            findings.Add(new EasFinding(MessageKey.EasPreflightAppleNotConnected, MessageKey.EasPreflightAppleNotConnectedFix, false, null, EasFixPlace.Storeasy, []));

        foreach (var target in targets)
            dto.Targets.Add(await JudgeAsync(target, repository.Profile, credentials, secret, findings, cancellationToken));

        dto.Findings = [.. findings.OrderByDescending(f => f.Blocking).Select(f => Describe(f, link))];
        dto.Blocking = findings.Any(f => f.Blocking);

        return Response<EasPreflightDto>.Success(dto);
    }

    private async Task<EasPreflightTargetDto> JudgeAsync(EasIosTarget target, EasIosProfile profile, List<ExpoIosCredentials> credentials, string secret, List<EasFinding> findings, CancellationToken cancellationToken)
    {
        var stored = credentials?.FirstOrDefault(c => string.Equals(c.BundleId, target.BundleId, StringComparison.OrdinalIgnoreCase));
        var signing = EasPreflightRules.SigningOf(stored, profile);
        var (appId, appleProfile, granted) = secret == null ? default : await ReadAppleAsync(secret, target.BundleId, signing, findings, cancellationToken);
        var evidence = new EasTargetEvidence(target.BundleId, profile, credentials != null, stored?.HasApiKey == true, signing, appId, appleProfile, EasPreflightRules.Entitlements(target, appId, granted));

        findings.AddRange(EasPreflightRules.Judge(evidence, _timeProvider.GetUtcNow().UtcDateTime));

        return new EasPreflightTargetDto
        {
            BundleId = target.BundleId,
            AppIdCapabilities = appId is { Found: true } ? [.. appId.Capabilities.Order(StringComparer.Ordinal)] : null,
            Entitlements = [.. evidence.Entitlements.Select(e => new EasPreflightEntitlementDto { Key = e.Needed.Key, Capability = e.Capability.Name, Source = e.Needed.Source, OnAppId = e.OnAppId, InProfile = e.InProfile })],
            ProfileState = appleProfile?.State ?? signing?.ProfileStatus,
            ProfileExpirationDate = appleProfile?.ExpirationDate ?? signing?.ProfileExpirationDate,
            CertificateExpirationDate = signing?.CertificateExpirationDate,
        };
    }

    /// <summary>
    /// The build profile and the static app config at the git ref; what cannot be read is reported and left null.
    /// </summary>
    private async Task<(EasIosProfile Profile, EasIosConfig Config, string ConfigFile)> ReadRepositoryAsync(int organizationId, EasProjectLink link, string profile, string reference, List<EasFinding> findings, CancellationToken cancellationToken)
    {
        var token = link.GitHubRepository == null ? null : await _secrets.OpenGitHubAsync(organizationId, cancellationToken);

        if (token == null)
        {
            findings.Add(Unknown(MessageKey.EasPreflightNoRepository, MessageKey.EasPreflightNoRepositoryFix));

            return default;
        }

        Dictionary<string, string> files;

        try
        {
            string[] paths = [_easJson, .. _dynamicConfigs, .. _staticConfigs, _nativeProject];
            var read = await Task.WhenAll(paths.Select(p => _gitHub.GetFileAsync(token, link.GitHubRepository, p, reference, cancellationToken)));

            files = paths.Zip(read).Where(f => f.Second != null).ToDictionary(f => f.First, f => f.Second.Content);
        }
        catch (StoreCallException ex)
        {
            findings.Add(Unknown(MessageKey.EasPreflightRepositoryUnreadable, MessageKey.EasPreflightNoRepositoryFix, SecretRedactor.RedactAndTrim(ex.Message, EasBuild.ErrorMaxLength)));

            return default;
        }

        var signing = EasIosProfile.Read(files.GetValueOrDefault(_easJson), profile);

        if (signing == null)
            findings.Add(Unknown(MessageKey.EasPreflightProfileUnknown, MessageKey.EasPreflightProfileUnknownFix, profile));

        // A simulator build is not signed: what the config asks for does not matter.
        if (signing?.Simulator == true)
            return (signing, null, null);

        if (files.ContainsKey(_nativeProject))
        {
            findings.Add(Unknown(MessageKey.EasPreflightConfigNative, MessageKey.EasPreflightEntitlementsFix));

            return (signing, null, null);
        }

        if (_dynamicConfigs.FirstOrDefault(files.ContainsKey) is string dynamicConfig)
        {
            findings.Add(Unknown(MessageKey.EasPreflightConfigDynamic, MessageKey.EasPreflightEntitlementsFix, dynamicConfig));

            return (signing, null, null);
        }

        var file = _staticConfigs.FirstOrDefault(files.ContainsKey);
        var config = file == null ? null : EasIosConfig.Read(files[file]);

        if (config != null)
            return (signing, config, file);

        findings.Add(Unknown(MessageKey.EasPreflightConfigMissing, MessageKey.EasPreflightEntitlementsFix));

        return (signing, null, null);
    }

    // The config's targets; without a config only the App Store record's bundle id is known.
    private static List<EasIosTarget> Targets(EasIosConfig config, string storeBundleId, List<EasFinding> findings)
    {
        var app = config?.Targets[0];

        if (app?.BundleId != null && storeBundleId != null && !string.Equals(app.BundleId, storeBundleId, StringComparison.OrdinalIgnoreCase))
            findings.Add(new EasFinding(MessageKey.EasPreflightBundleIdDiffers, MessageKey.EasPreflightBundleIdDiffersFix, false, app.BundleId, EasFixPlace.Storeasy, [storeBundleId]));

        var bundleId = app?.BundleId ?? storeBundleId;

        if (bundleId == null)
            return [];

        return [new EasIosTarget(bundleId, app?.Entitlements ?? []), .. config?.Targets.Skip(1) ?? []];
    }

    private async Task<List<ExpoIosCredentials>> ReadCredentialsAsync(string token, string projectId, List<EasFinding> findings, CancellationToken cancellationToken)
    {
        try
        {
            return await _expo.ListIosCredentialsAsync(token, projectId, cancellationToken);
        }
        catch (StoreCallException ex)
        {
            findings.Add(new EasFinding(MessageKey.EasPreflightCredentialsUnreadable, MessageKey.EasPreflightCredentialsUnreadableFix, false, null, EasFixPlace.Expo, [SecretRedactor.RedactAndTrim(ex.Message, EasBuild.ErrorMaxLength)]));

            return null;
        }
    }

    private async Task<(AppleAppId AppId, AppleProvisioningProfile Profile, IReadOnlySet<string> Granted)> ReadAppleAsync(string secret, string bundleId, ExpoIosSigning signing, List<EasFinding> findings, CancellationToken cancellationToken)
    {
        AppleAppId appId = null;
        AppleProvisioningProfile profile = null;

        try
        {
            appId = await _apple.ReadAppIdAsync(secret, bundleId, cancellationToken);
            profile = EasPreflightRules.AppleProfileOf(appId, signing);

            return (appId, profile, profile == null ? null : await _apple.ReadProfileEntitlementsAsync(secret, profile.Id, cancellationToken));
        }
        catch (StoreCallException ex)
        {
            findings.Add(new EasFinding(MessageKey.EasPreflightAppleUnreadable, MessageKey.EasPreflightAppleUnreadableFix, false, bundleId, EasFixPlace.Storeasy, [SecretRedactor.RedactAndTrim(ex.Message, EasBuild.ErrorMaxLength)]));

            return (appId, profile, null);
        }
    }

    private async Task<string> OpenAppleAsync(int organizationId, int? connectionId, CancellationToken cancellationToken)
    {
        if (connectionId == null)
            return null;

        var connection = await _storeConnectionRepository.GetFirstOrDefaultAsync(c => c.Id == connectionId && c.OrganizationId == organizationId && c.Store == StoreKind.Apple,
                                                                                 projection: c => new StoreConnection { EncryptedSecret = c.EncryptedSecret, EncryptedDataKey = c.EncryptedDataKey, KeyVersion = c.KeyVersion },
                                                                                 cancellationToken: cancellationToken);

        if (connection?.EncryptedSecret is not { Length: > 0 })
            return null;

        try
        {
            return Encoding.UTF8.GetString(_secretProtector.Unprotect(new ProtectedSecret(connection.EncryptedSecret, connection.EncryptedDataKey, connection.KeyVersion), StoreSecretContext.Connection(organizationId, StoreKind.Apple)));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private EasPreflightFindingDto Describe(EasFinding finding, EasProjectLink link) => new()
    {
        Code = finding.Code,
        Blocking = finding.Blocking,
        BundleId = finding.BundleId,
        Message = _localizer[finding.Code, [finding.BundleId ?? string.Empty, .. finding.Args]],
        Fix = _localizer[finding.FixKey, finding.BundleId ?? string.Empty],
        Url = finding.Place switch
        {
            EasFixPlace.Apple => _appleIdentifiersUrl,
            EasFixPlace.Expo => EasRules.CredentialsUrl(_options.WebsiteUrl, link.AccountName ?? string.Empty, link.Slug ?? string.Empty),
            _ => null,
        },
    };

    private static EasFinding Unknown(string code, string fix, params List<string> args) => new(code, fix, false, null, EasFixPlace.Storeasy, args);
}
