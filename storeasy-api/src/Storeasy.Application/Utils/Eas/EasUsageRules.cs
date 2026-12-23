using Storeasy.Application.Dtos.EasDtos;

namespace Storeasy.Application.Utils.Eas;

/// <summary>
/// Reads Expo's usage numbers. Expo measures builds in two ways: as a number of builds against a limit (with limits per
/// platform on some plans), and in US cents against the plan's build credit. The credit is used when the plan has one,
/// because builds of different platforms and machines cost different amounts. A missing or zero limit is never read as
/// "free": Expo sends the same for an unlimited plan and for a plan where every build is charged.
/// </summary>
public static class EasUsageRules
{
    /// <summary>
    /// From this share on storeasy warns (the same as eas-cli and Expo's own mails).
    /// </summary>
    public const int WarningPercent = 80;

    private static readonly EasPlatform[] _choices = [EasPlatform.Ios, EasPlatform.Android, EasPlatform.All];

    /// <summary>
    /// Builds of <paramref name="builds"/> that Expo may not have counted yet: the running ones, and for the credit also
    /// those started after Expo last updated it.
    /// </summary>
    public static List<EasPlatform> Pending(ExpoBuildUsage usage, IEnumerable<EasUsageBuild> builds)
        => [.. builds.Where(b => EasRules.IsActive(b.Status) || (HasCredit(usage) && b.Status is EasBuildStatus.Finished or EasBuildStatus.Errored && b.StartedDate > usage.Credit?.UpdatedDate)).Select(b => b.Platform)];

    /// <summary>
    /// The usage as shown and checked. <paramref name="pending"/> are the platforms of builds not counted yet.
    /// </summary>
    public static EasUsageDto Evaluate(ExpoBuildUsage usage, IReadOnlyList<EasPlatform> pending)
    {
        var free = string.IsNullOrEmpty(usage.PlanName) || string.Equals(usage.PlanName, "Free", StringComparison.OrdinalIgnoreCase);
        // eas-cli reads a full build counter as "included builds used up" on every plan, so it wins over the credit.
        var counterFull = usage.UnavailableReason == null && usage.Limit > 0 && usage.Used >= usage.Limit;
        var credit = HasCredit(usage) && !counterFull;
        var dto = new EasUsageDto
        {
            AccountName = usage.AccountName,
            PlanName = usage.PlanName,
            FreePlan = free,
            Unit = credit ? EasUsageUnit.CreditCents : EasUsageUnit.Builds,
            OverageCostCents = free ? 0 : usage.OverageCostCents,
            PeriodStart = usage.PeriodStart,
            ResetDate = usage.PeriodEnd,
            PendingBuilds = pending.Count,
            Note = usage.UnavailableReason,
            Platforms = [.. usage.Platforms.Where(p => p.Limit > 0).Select(p => new EasPlatformUsageDto { Platform = p.Platform, Used = p.Used, Limit = p.Limit })],
        };

        if (credit)
            (dto.Used, dto.Limit) = (usage.Credit.UsedCents, usage.Credit.LimitCents);
        else if (usage.UnavailableReason == null && usage.Limit > 0)
            (dto.Used, dto.Limit) = (usage.Used, usage.Limit);

        if (dto.Limit is double limit)
            dto.Percent = limit <= 0 ? 100 : (int)Math.Clamp(Math.Floor((dto.Used ?? 0) / limit * 100), 0, 100);

        // Expo already charges for builds of this period: whatever the counters say, the next one is charged too.
        var charged = !free && usage.OverageCostCents > 0;

        foreach (var choice in _choices)
        {
            var platforms = EasRules.Expand(choice);

            if (charged || IsOver(usage, dto, credit, pending, platforms))
                dto.OverLimit.Add(choice);
            else if (dto.Limit == null || (credit && dto.Percent >= WarningPercent && platforms.Any(p => !usage.Credit.CostCents.ContainsKey(p))))
                dto.Uncertain.Add(choice);
        }

        var usedUp = charged || dto.Used >= dto.Limit;

        dto.State = usedUp ? EasUsageState.UsedUp
                    : dto.Limit == null ? EasUsageState.Unknown
                    : dto.Percent >= WarningPercent || dto.OverLimit.Count > 0 ? EasUsageState.AlmostUsedUp
                    : EasUsageState.Available;

        return dto;
    }

    /// <summary>
    /// The usage of an account that could not be read: nothing is assumed about it.
    /// </summary>
    public static EasUsageDto Unknown(string accountName, string reason) => new() { State = EasUsageState.Unknown, AccountName = accountName, Note = reason, Uncertain = [.. _choices] };

    /// <summary>
    /// The account's billing page on expo.dev.
    /// </summary>
    public static string BillingUrl(string websiteUrl, string accountName)
        => string.IsNullOrEmpty(accountName) ? null : $"{websiteUrl.TrimEnd('/')}/accounts/{Uri.EscapeDataString(accountName)}/settings/billing";

    private static bool HasCredit(ExpoBuildUsage usage) => usage.Credit?.LimitCents != null;

    private static bool IsOver(ExpoBuildUsage usage, EasUsageDto dto, bool credit, IReadOnlyList<EasPlatform> pending, IReadOnlyList<EasPlatform> platforms)
    {
        // The build counter and its platform limits also hold for a plan with a credit when Expo sends them.
        if (dto.Platforms.Any(l => platforms.Contains(l.Platform) && l.Used + pending.Count(p => p == l.Platform) + 1 > l.Limit))
            return true;

        if (!credit)
            return dto.Limit is double limit && dto.Used + pending.Count + platforms.Count > limit;

        // Only what Expo charged for that platform in this period is known; a platform without a build adds nothing here
        // and is reported as uncertain near the end of the credit.
        var expected = pending.Concat(platforms).Sum(p => usage.Credit.CostCents.GetValueOrDefault(p));

        return dto.Used >= dto.Limit || dto.Used + expected > dto.Limit;
    }
}
