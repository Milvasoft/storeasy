using FluentAssertions;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Eas;
using Storeasy.Domain.Enums;

namespace Storeasy.UnitTests.UtilsTests;

[Trait("Utils Unit Tests", "EAS build usage: build counters and credits, platform limits, builds not counted yet, overage, free plans and accounts without a known limit.")]
public class EasUsageRulesTests
{
    private static readonly DateTime _updated = new(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

    private static ExpoBuildUsage Usage(double used, double limit, string plan = "Starter", double overage = 0, List<ExpoPlatformUsage> platforms = null, ExpoBuildCredit credit = null, string unavailable = null)
        => new("kuzey", plan, _updated.AddDays(-9), _updated.AddDays(21), used, limit, platforms ?? [], overage, unavailable, credit);

    [Theory]
    [InlineData(2, 30, EasUsageState.Available, 6)]
    [InlineData(24, 30, EasUsageState.AlmostUsedUp, 80)]
    [InlineData(30, 30, EasUsageState.UsedUp, 100)]
    [InlineData(35, 30, EasUsageState.UsedUp, 100)]
    public void Evaluate_ShouldTellTheStateFromTheBuildCounter(double used, double limit, EasUsageState state, int percent)
    {
        var usage = EasUsageRules.Evaluate(Usage(used, limit), []);

        usage.State.Should().Be(state);
        usage.Percent.Should().Be(percent);
        usage.Unit.Should().Be(EasUsageUnit.Builds);
        usage.OverLimit.Should().HaveCount(state == EasUsageState.UsedUp ? 3 : 0);
    }

    [Fact]
    public void Evaluate_ShouldCountBothPlatformsAsTwoBuilds_AndBuildsNotCountedYet()
    {
        EasUsageRules.Evaluate(Usage(29, 30), []).OverLimit.Should().Equal(EasPlatform.All);
        EasUsageRules.Evaluate(Usage(28, 30), [EasPlatform.Ios]).OverLimit.Should().Equal(EasPlatform.All);
        EasUsageRules.Evaluate(Usage(28, 30), [EasPlatform.Ios, EasPlatform.Android]).OverLimit.Should().HaveCount(3);
    }

    [Fact]
    public void Evaluate_ShouldRespectPlatformLimits()
    {
        var usage = EasUsageRules.Evaluate(Usage(16, 30, "Free", platforms: [new(EasPlatform.Ios, 15, 15), new(EasPlatform.Android, 1, 15)]), []);

        usage.OverLimit.Should().Equal(EasPlatform.Ios, EasPlatform.All);
        usage.State.Should().Be(EasUsageState.AlmostUsedUp);
        usage.FreePlan.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_ShouldNotTakeAMissingLimitForFree()
    {
        var usage = EasUsageRules.Evaluate(Usage(4, 0), []);

        usage.State.Should().Be(EasUsageState.Unknown);
        usage.Limit.Should().BeNull();
        usage.OverLimit.Should().BeEmpty();
        usage.Uncertain.Should().Equal(EasPlatform.Ios, EasPlatform.Android, EasPlatform.All);
        EasUsageRules.Evaluate(Usage(4, 30, unavailable: "down"), []).State.Should().Be(EasUsageState.Unknown);
    }

    [Fact]
    public void Evaluate_ShouldTreatOverageOfAPaidPlanAsUsedUp_AndIgnoreItOnTheFreePlan()
    {
        EasUsageRules.Evaluate(Usage(10, 30, overage: 200), []).Should().BeEquivalentTo(new { State = EasUsageState.UsedUp, OverageCostCents = 200 }, o => o.ExcludingMissingMembers());
        EasUsageRules.Evaluate(Usage(10, 30, "Free", overage: 200), []).Should().BeEquivalentTo(new { State = EasUsageState.Available, OverageCostCents = 0 }, o => o.ExcludingMissingMembers());
    }

    [Fact]
    public void Evaluate_ShouldUseTheBuildCredit_WithTheCostSeenPerPlatform()
    {
        var credit = new ExpoBuildCredit(4200, 4500, _updated, new Dictionary<EasPlatform, double> { [EasPlatform.Ios] = 400 });
        var usage = EasUsageRules.Evaluate(Usage(12, 0, credit: credit), []);

        usage.Unit.Should().Be(EasUsageUnit.CreditCents);
        (usage.Used, usage.Limit).Should().Be((4200, 4500));
        usage.OverLimit.Should().Equal(EasPlatform.Ios, EasPlatform.All);
        usage.Uncertain.Should().Equal([EasPlatform.Android], "what an Android build costs is not known near the end of the credit");
    }

    [Fact]
    public void Pending_ShouldHoldRunningBuilds_AndForACreditTheOnesAfterItsUpdate()
    {
        EasUsageBuild[] builds = [new(EasPlatform.Ios, EasBuildStatus.InQueue, _updated.AddDays(-1)), new(EasPlatform.Android, EasBuildStatus.Finished, _updated.AddHours(1)), new(EasPlatform.Android, EasBuildStatus.Canceled, _updated.AddHours(1))];

        EasUsageRules.Pending(Usage(1, 30), builds).Should().Equal(EasPlatform.Ios);
        EasUsageRules.Pending(Usage(1, 30, credit: new ExpoBuildCredit(0, 4500, _updated, [])), builds).Should().Equal(EasPlatform.Ios, EasPlatform.Android);
    }
}
