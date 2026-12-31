using Microsoft.EntityFrameworkCore;
using Milvasoft.DataAccess.EfCore.Bulk.DbContextBase;
using Milvasoft.DataAccess.EfCore.Configuration;
using Storeasy.Domain;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Aso;
using Storeasy.Domain.Assets;
using Storeasy.Domain.Content;
using Storeasy.Domain.Monetization;
using Storeasy.Domain.Intake;
using Storeasy.Domain.Organizations;
using Storeasy.Domain.Storefronts;
using Storeasy.Domain.Stores;
using Storeasy.Domain.Studio;
using Storeasy.Domain.Events;
using Storeasy.Domain.Experiments;
using Storeasy.Domain.Feedback;
using Storeasy.Domain.Notifications;
using Storeasy.Domain.Rules;
using Storeasy.Domain.TestFlight;
using Storeasy.Domain.MsStore;
using Storeasy.Domain.Tokens;
using Storeasy.Domain.Chrome;
using Storeasy.Domain.Firefox;
using Storeasy.Domain.Eas;
using Storeasy.Domain.Registries;
using Storeasy.Domain.Winget;

namespace Storeasy.Infrastructure.Persistence.Context;

/// <summary>
/// Handles all database operations. Inherits <see cref="StoreasyDbContext"/>
/// </summary>
/// 
/// <remarks>
/// <para> You must register <see cref="IDataAccessConfiguration"/> in your application startup. </para>
/// <para> If <see cref="IDataAccessConfiguration"/>'s AuditDeleter, AuditModifier or AuditCreator is true
///        and HttpMethod is POST,PUT or DELETE it will gets performer user in constructor from database.
///        This can affect performance little bit. But you want audit every record easily you must use this :( </para>
/// </remarks>
public class StoreasyDbContext(DbContextOptions options) : MilvaBulkDbContext(options)
{
#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
    public DbSet<MigrationHistory> MigrationHistory { get; set; }
    public DbSet<EfMigrationHistory> EfMigrationHistory { get; set; }
    public DbSet<ActivityLog> ActivityLogs { get; set; }
    public DbSet<Permission> Permissions { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<RolePermissionRelation> RolePermissionRelations { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<UserRoleRelation> UserRoleRelations { get; set; }
    public DbSet<UserSession> UserSessions { get; set; }
    public DbSet<UserSessionHistory> UserSessionHistories { get; set; }
    public DbSet<Language> Languages { get; set; }
    public DbSet<InternalNotification> InternalNotifications { get; set; }
    public DbSet<IdempotencyKey> IdempotencyKeys { get; set; }
    public DbSet<FeatureFlag> FeatureFlags { get; set; }
    public DbSet<Organization> Organizations { get; set; }
    public DbSet<OrganizationMember> OrganizationMembers { get; set; }
    public DbSet<OrganizationInvitation> OrganizationInvitations { get; set; }
    public DbSet<StoreConnection> StoreConnections { get; set; }
    public DbSet<StoreAuditLog> StoreAuditLogs { get; set; }
    public DbSet<AccountToken> AccountTokens { get; set; }
    public DbSet<StoreJob> StoreJobs { get; set; }
    public DbSet<StoreJobStep> StoreJobSteps { get; set; }
    public DbSet<Asset> Assets { get; set; }
    public DbSet<App> Apps { get; set; }
    public DbSet<StoreApp> StoreApps { get; set; }
    public DbSet<Build> Builds { get; set; }
    public DbSet<SavedAnswer> SavedAnswers { get; set; }
    public DbSet<ChangePlan> ChangePlans { get; set; }
    public DbSet<AssistedStep> AssistedSteps { get; set; }
    public DbSet<ProductGroup> ProductGroups { get; set; }
    public DbSet<StoreProduct> StoreProducts { get; set; }
    public DbSet<MockupTemplate> MockupTemplates { get; set; }
    public DbSet<MockupSlot> MockupSlots { get; set; }
    public DbSet<MockupCaption> MockupCaptions { get; set; }
    public DbSet<WebhookEndpoint> WebhookEndpoints { get; set; }
    public DbSet<WebhookEvent> WebhookEvents { get; set; }
    public DbSet<AppVersionState> AppVersionStates { get; set; }
    public DbSet<NotificationPreference> NotificationPreferences { get; set; }
    public DbSet<OrganizationWebhook> OrganizationWebhooks { get; set; }
    public DbSet<WebhookDelivery> WebhookDeliveries { get; set; }
    public DbSet<DeadlineReminder> DeadlineReminders { get; set; }
    public DbSet<RejectionCase> RejectionCases { get; set; }
    public DbSet<StoreReview> StoreReviews { get; set; }
    public DbSet<ReviewRead> ReviewReads { get; set; }
    public DbSet<SavedReply> SavedReplies { get; set; }
    public DbSet<BetaGroup> BetaGroups { get; set; }
    public DbSet<BetaTester> BetaTesters { get; set; }
    public DbSet<BetaBuild> BetaBuilds { get; set; }
    public DbSet<BetaAppLocalization> BetaAppLocalizations { get; set; }
    public DbSet<RuleWatchSource> RuleSources { get; set; }
    public DbSet<RuleProposal> RuleProposals { get; set; }
    public DbSet<MsProduct> MsProducts { get; set; }
    public DbSet<MsSubmission> MsSubmissions { get; set; }
    public DbSet<MsSavedDraft> MsSavedDrafts { get; set; }
    public DbSet<MsFlight> MsFlights { get; set; }
    public DbSet<MsFlightGroup> MsFlightGroups { get; set; }
    public DbSet<MsAddon> MsAddons { get; set; }
    public DbSet<MsInstallerPackage> MsInstallerPackages { get; set; }
    public DbSet<WingetPackage> WingetPackages { get; set; }
    public DbSet<WingetPullRequest> WingetPullRequests { get; set; }
    public DbSet<ChromeItem> ChromeItems { get; set; }
    public DbSet<FirefoxAddon> FirefoxAddons { get; set; }
    public DbSet<PersonalAccessToken> PersonalAccessTokens { get; set; }
    public DbSet<CiToken> CiTokens { get; set; }
    public DbSet<UploadToken> UploadTokens { get; set; }
    public DbSet<TrustedPublisher> TrustedPublishers { get; set; }
    public DbSet<DeliveryRule> DeliveryRules { get; set; }
    public DbSet<ArtifactPullSource> ArtifactPullSources { get; set; }
    public DbSet<IntakeSetting> IntakeSettings { get; set; }
    public DbSet<ArtifactSession> ArtifactSessions { get; set; }
    public DbSet<OrganizationRole> OrganizationRoles { get; set; }
    public DbSet<UserExternalLogin> UserExternalLogins { get; set; }
    public DbSet<WebPushSubscription> WebPushSubscriptions { get; set; }
    public DbSet<EmailOutboxItem> EmailOutbox { get; set; }
    public DbSet<SystemSetting> SystemSettings { get; set; }
    public DbSet<OrganizationAiSetting> OrganizationAiSettings { get; set; }
    public DbSet<PreReview> PreReviews { get; set; }
    public DbSet<AsoTrackedKeyword> AsoTrackedKeywords { get; set; }
    public DbSet<AsoKeywordRank> AsoKeywordRanks { get; set; }
    public DbSet<AsoCompetitorRank> AsoCompetitorRanks { get; set; }
    public DbSet<AsoKeywordMetric> AsoKeywordMetrics { get; set; }
    public DbSet<StoreMetric> StoreMetrics { get; set; }
    public DbSet<StoreMetricFeed> StoreMetricFeeds { get; set; }
    public DbSet<StoreDownloadPeriod> StoreDownloadPeriods { get; set; }
    public DbSet<AsoExperiment> AsoExperiments { get; set; }
    public DbSet<TrackedPackage> TrackedPackages { get; set; }
    public DbSet<TrackedPackageVersion> TrackedPackageVersions { get; set; }
    public DbSet<PackageAlert> PackageAlerts { get; set; }
    public DbSet<RegistryTokenReminder> RegistryTokenReminders { get; set; }
    public DbSet<PackageGroup> PackageGroups { get; set; }
    public DbSet<PackageDownloadDay> PackageDownloadDays { get; set; }
    public DbSet<RegistryConnection> RegistryConnections { get; set; }
    public DbSet<RegistryPlan> RegistryPlans { get; set; }

    /// <summary>
    /// Expo access tokens of the organizations.
    /// </summary>
    public DbSet<ExpoConnection> ExpoConnections { get; set; }

    /// <summary>
    /// EAS build settings of the organizations.
    /// </summary>
    public DbSet<EasSetting> EasSettings { get; set; }

    /// <summary>
    /// EAS projects linked to apps.
    /// </summary>
    public DbSet<EasProjectLink> EasProjectLinks { get; set; }

    /// <summary>
    /// EAS builds of linked projects.
    /// </summary>
    public DbSet<EasBuild> EasBuilds { get; set; }

    /// <summary>
    /// EAS Submit submissions storeasy started.
    /// </summary>
    public DbSet<EasSubmission> EasSubmissions { get; set; }

    /// <summary>
    /// Daily sales of the store connections.
    /// </summary>
    public DbSet<RevenueDay> RevenueDays { get; set; }

    /// <summary>
    /// Sales report reading per store connection.
    /// </summary>
    public DbSet<RevenueFeed> RevenueFeeds { get; set; }

    /// <summary>
    /// Daily App Store subscription counts.
    /// </summary>
    public DbSet<RevenueSubscriptionDay> RevenueSubscriptionDays { get; set; }

    /// <summary>
    /// Daily App Store subscription events.
    /// </summary>
    public DbSet<RevenueSubscriptionEvent> RevenueSubscriptionEvents { get; set; }

    /// <summary>
    /// ECB euro reference rates.
    /// </summary>
    public DbSet<ExchangeRate> ExchangeRates { get; set; }

    /// <summary>
    /// RevenueCat keys of the organizations.
    /// </summary>
    public DbSet<RevenueCatConnection> RevenueCatConnections { get; set; }

    /// <summary>
    /// RevenueCat projects linked to apps.
    /// </summary>
    public DbSet<RevenueCatProjectLink> RevenueCatProjectLinks { get; set; }

    /// <summary>
    /// RevenueCat metrics per app and day.
    /// </summary>
    public DbSet<RevenueCatSnapshot> RevenueCatSnapshots { get; set; }

    /// <summary>
    /// OpenPanel connections of the organizations.
    /// </summary>
    public DbSet<OpenPanelConnection> OpenPanelConnections { get; set; }

    /// <summary>
    /// Websites followed on the marketing screen.
    /// </summary>
    public DbSet<MarketingSite> MarketingSites { get; set; }

    /// <summary>
    /// Products put together from several apps, sites and packages on the marketing screen.
    /// </summary>
    public DbSet<MarketingProject> MarketingProjects { get; set; }

    /// <summary>
    /// Visits and Google Search results per site and day.
    /// </summary>
    public DbSet<SiteTrafficDay> SiteTrafficDays { get; set; }

    /// <summary>
    /// The organizations' own stores.
    /// </summary>
    public DbSet<Storefront> Storefronts { get; set; }

    /// <summary>
    /// Apps of the own stores.
    /// </summary>
    public DbSet<StorefrontApp> StorefrontApps { get; set; }

    /// <summary>
    /// Packages published in the own stores.
    /// </summary>
    public DbSet<StorefrontRelease> StorefrontReleases { get; set; }

    /// <summary>
    /// Downloads from the own stores per version and day.
    /// </summary>
    public DbSet<StorefrontDownloadDay> StorefrontDownloadDays { get; set; }
#pragma warning restore CS1591 // Missing XML comment for publicly visible type or member

    /// <summary>
    /// Configures what attributes cannot express, in addition to the base Milvasoft model configuration.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // The e-mail is optional (empty for the seeded root user), so only a set e-mail must be unique; NULLs are
        // distinct anyway. The index name is what UserUniqueConstraintHelper maps to MessageKey.EmailExists.
        modelBuilder.Entity<User>()
                    .HasIndex(u => u.NormalizedEmail)
                    .IsUnique()
                    .HasFilter("\"NormalizedEmail\" <> ''");

        // Idempotency keys are scoped to their caller: the composite key is the dedupe itself, so a retry
        // conflicts on insert and one user can never consume another's key. No surrogate id, no navigations.
        modelBuilder.Entity<IdempotencyKey>()
                    .HasKey(k => new { k.UserId, k.Key });
    }
}