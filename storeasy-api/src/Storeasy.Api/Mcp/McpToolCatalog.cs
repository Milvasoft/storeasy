using Storeasy.Application.Features.Answers.CopySavedAnswers;
using Storeasy.Application.Features.Answers.GetSavedAnswers;
using Storeasy.Application.Features.Answers.PlanDataSafety;
using Storeasy.Application.Features.Answers.UpdateSavedAnswers;
using Storeasy.Application.Features.Apps.AddGoogleApp;
using Storeasy.Application.Features.Apps.DeleteApp;
using Storeasy.Application.Features.Apps.GetAppDetail;
using Storeasy.Application.Features.Apps.GetAppList;
using Storeasy.Application.Features.Apps.LinkStoreApp;
using Storeasy.Application.Features.Apps.ReorderApps;
using Storeasy.Application.Features.Apps.SetAppAlertsMuted;
using Storeasy.Application.Features.Apps.SetAppHidden;
using Storeasy.Application.Features.Apps.SyncApps;
using Storeasy.Application.Features.Apps.UnlinkStoreApp;
using Storeasy.Application.Features.Apps.UpdateAppProfile;
using Storeasy.Application.Features.Artifacts.DeliverArtifactSession;
using Storeasy.Application.Features.Artifacts.RedeliverArtifactSession;
using Storeasy.Application.Features.Artifacts.GetArtifactSessionDetail;
using Storeasy.Application.Features.Artifacts.GetArtifactSessionList;
using Storeasy.Application.Features.Artifacts.GetArtifactSummary;
using Storeasy.Application.Features.AsoExperiments.GetAsoExperimentDetail;
using Storeasy.Application.Features.AsoExperiments.GetAsoExperimentExport;
using Storeasy.Application.Features.AsoExperiments.GetAsoExperimentOverview;
using Storeasy.Application.Features.AsoExperiments.PlanAsoExperiment;
using Storeasy.Application.Features.AsoExperiments.RecordAsoExperimentResult;
using Storeasy.Application.Features.AsoExperiments.SaveAsoExperiment;
using Storeasy.Application.Features.AsoExperiments.SyncAsoExperiments;
using Storeasy.Application.Features.AsoExperiments.UpdateAsoExperimentChecklist;
using Storeasy.Application.Features.AssistedSteps.CompleteAssistedStep;
using Storeasy.Application.Features.AssistedSteps.GetAssistedStepDetail;
using Storeasy.Application.Features.AssistedSteps.GetAssistedStepList;
using Storeasy.Application.Features.AssistedSteps.HandOffAssistedStep;
using Storeasy.Application.Features.Builds.GetBuildDownloadUrl;
using Storeasy.Application.Features.Builds.GetBuildList;
using Storeasy.Application.Features.Builds.PlanBuildLink;
using Storeasy.Application.Features.Builds.PlanBundleUpload;
using Storeasy.Application.Features.Builds.PlanExportCompliance;
using Storeasy.Application.Features.ChangePlans.DiscardChangePlan;
using Storeasy.Application.Features.ChangePlans.GetChangePlanDetail;
using Storeasy.Application.Features.ChangePlans.GetChangePlanList;
using Storeasy.Application.Features.ChangePlans.RejectChangePlan;
using Storeasy.Application.Features.DeliveryRules.GetDeliveryRules;
using Storeasy.Application.Features.Iap.GetIapDetail;
using Storeasy.Application.Features.Iap.GetIapList;
using Storeasy.Application.Features.Iap.GetIapPricePoints;
using Storeasy.Application.Features.Iap.GetIapPrices;
using Storeasy.Application.Features.Iap.PlanIapChanges;
using Storeasy.Application.Features.Listings.GetAgeRating;
using Storeasy.Application.Features.AsoImpact.GetAsoImpact;
using Storeasy.Application.Features.AsoImpact.GetAsoImpactEvents;
using Storeasy.Application.Features.AsoImpact.GetAsoImpactRecent;
using Storeasy.Application.Features.AsoKeywords.GetAsoKeywordCoverage;
using Storeasy.Application.Features.AsoKeywords.GetAsoKeywordRanks;
using Storeasy.Application.Features.AsoKeywords.GetAsoKeywordResearch;
using Storeasy.Application.Features.AsoKeywords.GetAsoKeywordSeeds;
using Storeasy.Application.Features.AsoKeywords.GetAsoTrackedKeywords;
using Storeasy.Application.Features.AsoKeywords.ResearchAsoKeywords;
using Storeasy.Application.Features.AsoKeywords.SuggestAsoKeywordSeeds;
using Storeasy.Application.Features.AsoKeywords.TrackAsoKeywords;
using Storeasy.Application.Features.AsoKeywords.UntrackAsoKeywords;
using Storeasy.Application.Features.Dashboard.GetDashboard;
using Storeasy.Application.Features.Dashboard.GetRevenue;
using Storeasy.Application.Features.Dashboard.GetRevenueSources;
using Storeasy.Application.Features.Dashboard.GetRevenueCatProjects;
using Storeasy.Application.Features.Dashboard.LinkRevenueCatProject;
using Storeasy.Application.Features.Dashboard.SyncRevenue;
using Storeasy.Application.Features.Eas.CancelEasBuild;
using Storeasy.Application.Features.Eas.GetEasApp;
using Storeasy.Application.Features.Eas.GetEasBuild;
using Storeasy.Application.Features.Eas.GetEasPreflight;
using Storeasy.Application.Features.Eas.GetEasProfiles;
using Storeasy.Application.Features.Eas.GetEasProjectList;
using Storeasy.Application.Features.Eas.GetEasSubmission;
using Storeasy.Application.Features.Eas.GetEasSubmissionList;
using Storeasy.Application.Features.Eas.GetEasUsage;
using Storeasy.Application.Features.Eas.SaveEasChain;
using Storeasy.Application.Features.Eas.LinkEasProject;
using Storeasy.Application.Features.Eas.SendEasBuildToIntake;
using Storeasy.Application.Features.Eas.SyncEasBuilds;
using Storeasy.Application.Features.Registries.AddTrackedPackage;
using Storeasy.Application.Features.Registries.GetPackageAlertList;
using Storeasy.Application.Features.Registries.GetPackageDownloads;
using Storeasy.Application.Features.Registries.GetPackageListing;
using Storeasy.Application.Features.Registries.GetPackageGroupList;
using Storeasy.Application.Features.Registries.GetPackageGroupSuggestions;
using Storeasy.Application.Features.Registries.SavePackageGroup;
using Storeasy.Application.Features.Registries.RemovePackageGroup;
using Storeasy.Application.Features.Registries.GetPackageSetup;
using Storeasy.Application.Features.Registries.GetTokenReminderList;
using Storeasy.Application.Features.Registries.RemoveTokenReminder;
using Storeasy.Application.Features.Registries.SavePackageSetup;
using Storeasy.Application.Features.Registries.SaveTokenReminder;
using Storeasy.Application.Features.Registries.GetTrackedPackage;
using Storeasy.Application.Features.Registries.GetTrackedPackageList;
using Storeasy.Application.Features.Registries.RemoveTrackedPackage;
using Storeasy.Application.Features.Registries.DetectReleaseSettings;
using Storeasy.Application.Features.Registries.GetRegistryPlan;
using Storeasy.Application.Features.Registries.GetRegistryPlanList;
using Storeasy.Application.Features.Registries.GetReleaseSettings;
using Storeasy.Application.Features.Registries.PlanRegistryOperation;
using Storeasy.Application.Features.Registries.PlanRegistryRelease;
using Storeasy.Application.Features.Registries.RejectRegistryPlan;
using Storeasy.Application.Features.Registries.SaveReleaseSettings;
using Storeasy.Application.Features.Registries.SyncTrackedPackage;
using Storeasy.Application.Features.Listings.GetCategories;
using Storeasy.Application.Features.Listings.GetListing;
using Storeasy.Application.Features.Listings.GetListingByField;
using Storeasy.Application.Features.Listings.GetListingDetails;
using Storeasy.Application.Features.Listings.GetPricePoints;
using Storeasy.Application.Features.Listings.GetPricing;
using Storeasy.Application.Features.Listings.GetReviewInfo;
using Storeasy.Application.Features.Listings.PlanAgeRating;
using Storeasy.Application.Features.Listings.PlanCategories;
using Storeasy.Application.Features.Listings.PlanListing;
using Storeasy.Application.Features.Listings.PlanPricing;
using Storeasy.Application.Features.Listings.PlanReviewInfo;
using Storeasy.Application.Features.Listings.SuggestCategories;
using Storeasy.Application.Features.Listings.SuggestListingField;
using Storeasy.Application.Features.Marketing.GetMarketingOverview;
using Storeasy.Application.Features.Marketing.GetMarketingProject;
using Storeasy.Application.Features.Marketing.GetMarketingProjects;
using Storeasy.Application.Features.Marketing.GetMarketingSources;
using Storeasy.Application.Features.Marketing.GetOpenPanelProjects;
using Storeasy.Application.Features.Marketing.RemoveMarketingProject;
using Storeasy.Application.Features.Marketing.RemoveMarketingSite;
using Storeasy.Application.Features.Marketing.SaveMarketingProject;
using Storeasy.Application.Features.Marketing.SaveMarketingSite;
using Storeasy.Application.Features.Marketing.SyncMarketing;
using Storeasy.Application.Features.OwnStore.GetStorefront;
using Storeasy.Application.Features.OwnStore.GetStorefrontApp;
using Storeasy.Application.Features.OwnStore.PublishStorefrontRelease;
using Storeasy.Application.Features.OwnStore.RemoveStorefrontApp;
using Storeasy.Application.Features.OwnStore.RemoveStorefrontRelease;
using Storeasy.Application.Features.OwnStore.RenewStorefrontLink;
using Storeasy.Application.Features.OwnStore.SaveStorefront;
using Storeasy.Application.Features.OwnStore.SaveStorefrontApp;
using Storeasy.Application.Features.OwnStore.UpdateStorefrontRelease;
using Storeasy.Application.Features.Media.GetMediaSets;
using Storeasy.Application.Features.Media.PlanMediaSet;
using Storeasy.Application.Features.Mockups.CreateMockupTemplate;
using Storeasy.Application.Features.Mockups.ExportMockups;
using Storeasy.Application.Features.Mockups.GetMockupExportManifest;
using Storeasy.Application.Features.Mockups.GetMockupExportPlan;
using Storeasy.Application.Features.Mockups.GetMockupFrames;
using Storeasy.Application.Features.Mockups.GetMockupStarterTemplates;
using Storeasy.Application.Features.Mockups.GetMockupTemplateDetail;
using Storeasy.Application.Features.Mockups.GetMockupTemplateList;
using Storeasy.Application.Features.Mockups.RenderMockupPreview;
using Storeasy.Application.Features.Mockups.SaveMockupCaptions;
using Storeasy.Application.Features.Mockups.SuggestMockupCaptions;
using Storeasy.Application.Features.Mockups.UpdateMockupTemplate;
using Storeasy.Application.Features.MsStore.AddMsProduct;
using Storeasy.Application.Features.MsStore.ApplyMsChange;
using Storeasy.Application.Features.MsStore.CheckMsInstaller;
using Storeasy.Application.Features.MsStore.GetMsAddonList;
using Storeasy.Application.Features.MsStore.GetMsContent;
using Storeasy.Application.Features.MsStore.GetMsFlightList;
using Storeasy.Application.Features.MsStore.GetMsInstallerPackageList;
using Storeasy.Application.Features.MsStore.GetMsProductDetail;
using Storeasy.Application.Features.MsStore.GetMsSavedDraftDetail;
using Storeasy.Application.Features.MsStore.GetMsSavedDraftList;
using Storeasy.Application.Features.MsStore.GetMsSubmissionList;
using Storeasy.Application.Features.MsStore.SaveMsFlightGroup;
using Storeasy.Application.Features.Chrome.AddChromeItem;
using Storeasy.Application.Features.Chrome.GetChromeItem;
using Storeasy.Application.Features.Chrome.PlanChromeChange;
using Storeasy.Application.Features.Chrome.SyncChrome;
using Storeasy.Application.Features.Firefox.AddFirefoxAddon;
using Storeasy.Application.Features.Firefox.GetFirefoxAddon;
using Storeasy.Application.Features.Firefox.PlanFirefoxChange;
using Storeasy.Application.Features.Firefox.SyncFirefox;
using Storeasy.Application.Features.Winget.AddWingetPackage;
using Storeasy.Application.Features.Winget.GetWingetManifest;
using Storeasy.Application.Features.Winget.GetWingetPackage;
using Storeasy.Application.Features.Winget.GetWingetPullRequestList;
using Storeasy.Application.Features.Winget.PlanWingetChange;
using Storeasy.Application.Features.Winget.SyncWinget;
using Storeasy.Application.Features.Organizations.GetMemberList;
using Storeasy.Application.Features.PurchaseSettings.GetSandboxTesterList;
using Storeasy.Application.Features.PurchaseSettings.GetServerNotifications;
using Storeasy.Application.Features.PurchaseSettings.PlanSandboxTesters;
using Storeasy.Application.Features.PurchaseSettings.PlanServerNotifications;
using Storeasy.Application.Features.Readiness.GetAppCompliance;
using Storeasy.Application.Features.Readiness.GetAppsOverview;
using Storeasy.Application.Features.Readiness.GetOrganizationCompliance;
using Storeasy.Application.Features.Readiness.GetReadiness;
using Storeasy.Application.Features.PreReviews.GetPreReviewDetail;
using Storeasy.Application.Features.PreReviews.GetPreReviewList;
using Storeasy.Application.Features.Rejections.CloseRejectionCase;
using Storeasy.Application.Features.Rejections.GetRejectionCaseDetail;
using Storeasy.Application.Features.Rejections.GetRejectionCaseList;
using Storeasy.Application.Features.Rejections.GetRejectionHistory;
using Storeasy.Application.Features.Rejections.MarkRejectionReplySent;
using Storeasy.Application.Features.Rejections.OpenRejectionCase;
using Storeasy.Application.Features.Rejections.UpdateRejectionChecklist;
using Storeasy.Application.Features.Rejections.UpdateRejectionReplyDraft;
using Storeasy.Application.Features.Rejections.UpdateRejectionText;
using Storeasy.Application.Features.Releases.GetPlayTesters;
using Storeasy.Application.Features.Releases.GetReleaseOverview;
using Storeasy.Application.Features.Releases.PlanPlayTesters;
using Storeasy.Application.Features.Releases.PlanRelease;
using Storeasy.Application.Features.Releases.PlanRollout;
using Storeasy.Application.Features.Releases.PlanVersionCreate;
using Storeasy.Application.Features.Reviews.CreateSavedReply;
using Storeasy.Application.Features.StoreMetrics.EnableAppleAnalytics;
using Storeasy.Application.Features.StoreMetrics.GetDownloadTotals;
using Storeasy.Application.Features.StoreMetrics.GetStoreMetricFeeds;
using Storeasy.Application.Features.StoreMetrics.GetStoreMetrics;
using Storeasy.Application.Features.StoreMetrics.GetStoreMetricsSummary;
using Storeasy.Application.Features.StoreMetrics.SyncStoreMetrics;
using Storeasy.Application.Features.Reviews.DeleteSavedReply;
using Storeasy.Application.Features.Reviews.GetReviewList;
using Storeasy.Application.Features.Reviews.GetSavedReplyList;
using Storeasy.Application.Features.Reviews.MarkReviewsRead;
using Storeasy.Application.Features.Reviews.ReplyToReview;
using Storeasy.Application.Features.Reviews.SaveReviewReplyDraft;
using Storeasy.Application.Features.Reviews.SyncReviews;
using Storeasy.Application.Features.Reviews.UpdateSavedReply;
using Storeasy.Application.Features.Rules.GetRuleCatalog;
using Storeasy.Application.Features.Rules.GetRuleDetail;
using Storeasy.Application.Features.Rules.GetRuleList;
using Storeasy.Application.Features.StoreAuditLogs.GetStoreAuditLogList;
using Storeasy.Application.Features.StoreConnections.GetStoreConnectionList;
using Storeasy.Application.Features.StoreJobs.CancelStoreJob;
using Storeasy.Application.Features.StoreJobs.GetStoreJobDetail;
using Storeasy.Application.Features.StoreJobs.GetStoreJobList;
using Storeasy.Application.Features.Subscriptions.ConvertSubscriptionPrices;
using Storeasy.Application.Features.Subscriptions.GetSubscriptionDetail;
using Storeasy.Application.Features.Subscriptions.GetSubscriptionGroups;
using Storeasy.Application.Features.Subscriptions.GetSubscriptionOffers;
using Storeasy.Application.Features.Subscriptions.GetSubscriptionPricePoints;
using Storeasy.Application.Features.Subscriptions.GetSubscriptionPrices;
using Storeasy.Application.Features.Subscriptions.PlanSubscriptionChanges;
using Storeasy.Application.Features.Subscriptions.SyncStoreProducts;
using Storeasy.Application.Features.TestFlight.CreateBetaGroup;
using Storeasy.Application.Features.TestFlight.GetBetaBuildList;
using Storeasy.Application.Features.TestFlight.GetBetaGroupList;
using Storeasy.Application.Features.TestFlight.GetBetaLocalizationList;
using Storeasy.Application.Features.TestFlight.GetBetaTesterList;
using Storeasy.Application.Features.TestFlight.SubmitBetaReview;
using Storeasy.Application.Features.TestFlight.SyncTestFlight;
using Storeasy.Application.Features.TestFlight.UpdateBetaGroup;
using Storeasy.Application.Features.TestFlight.UpdateBetaGroupBuilds;
using Storeasy.Application.Features.TestFlight.UpdateBetaGroupTesters;
using Storeasy.Application.Features.TestFlight.UpdateBetaLocalization;
using Storeasy.Application.Features.TestFlight.UpdateWhatToTest;
using Storeasy.Domain;
using Storeasy.Domain.Enums;


namespace Storeasy.Api.Mcp;

/// <summary>
/// The tools of the remote MCP (docs/urun-plani.md 2.6, 11.7): every API row of the coverage matrix that exists, named
/// after the store-ops tools where they overlap (one storeasy tool covers both stores). Store writes are plans only: a plan
/// tool returns the diff and the plan id, <c>plans_approve</c> applies it with the same permission and typed confirmation as
/// the web (<c>confirm: true</c> plus <c>confirmText</c> for review submission and production). Connections are read only
/// here; tokens and secrets are never handled by MCP. <c>artifact_upload</c> belongs to the local bridge only.
/// </summary>
public static class McpToolCatalog
{
    private const string _planNote = " Returns a change plan (diff, warnings, store calls); nothing is written until plans_approve with the plan id.";

    private static readonly string[] _imageTypes = [".png", ".jpg", ".jpeg"];

    /// <summary>
    /// Every tool, in listing order.
    /// </summary>
    public static IReadOnlyList<McpToolDefinition> Tools { get; } = Build();

    /// <summary>
    /// Tool by name, or null.
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public static McpToolDefinition Find(string name) => Tools.FirstOrDefault(t => t.Name == name);

    private static List<McpToolDefinition> Build() => [.. PlainTools(), .. McpCustomTools.All];

    private static List<McpToolDefinition> PlainTools() =>
    [
        // Apps and overview
        Read<GetDashboardQuery>("dashboard_get", "The organization dashboard of a period (days 7, 30, 90, or from and to), compared with the previous period of the same length: revenue (proceeds from the App Store and Google Play sales reports, in the organization's reporting currency; Play proceeds are estimated until the month's earnings report), units, downloads, page views, conversion, average rating and new reviews, RevenueCat figures shown apart (MRR, active subscriptions and trials, never added to the store revenue), the App Store subscription reports shown apart too (subscriptions: active, trials, paid offers, billing retry, grace period, trial conversion, churn, estimated MRR; describe the same purchases, so never add them to the revenue or to RevenueCat), daily revenue and downloads per app, one row per app (revenue, downloads, rating, version state per store, open rejections, last release) and what needs attention (refused or expiring credentials, open rejections, failed jobs and EAS builds, plans waiting for approval, compliance deadlines of the next 30 days, package alerts)."),
        Read<GetRevenueQuery>("revenue_get", "The revenue of a period from the stores' sales reports: proceeds and sales in the reporting currency, units, the change against the previous period, daily, by country, product type (App, InApp, Subscription, Other), app and store, and RevenueCat's figures apart. subscriptions holds the App Store subscription reports of the period, in total with products and Apple's event names, and per app in subscriptionsByApp: active standard price subscriptions, free trials, paid offers, billing retry and grace period on the latest report day; new subscriptions, trial starts and conversions, renewals, cancellations, reactivations and refunds in the period; mrrProceeds (after Apple's commission) and mrrSales (customer price) are estimates for standard price subscriptions only (mrrSubscriptions says how many). They describe the same purchases as the proceeds and RevenueCat: never add them together. null without subscriptions, or with a country, another store or another product type. Filters: appId, store, country (ISO 3166 alpha-2), productType, from and to or days. Currencies without an ECB rate are named and left out."),
        Read<GetRevenueSourcesQuery>("revenue_sources_get", "The revenue sources: each store connection's sales report reading (App Store vendor number, Play reports bucket, state, latest day read, error, latest subscription report day and its error; the Microsoft Store has no sales API), each RevenueCat key's name, fingerprint and state, the project links with their connection, the reporting currency."),
        Read<GetRevenueCatProjectsQuery>("revenuecat_projects_list", "The RevenueCat projects the organization's keys reach, with the connection of each (connectionId, connectionName), the app it is linked to and when its metrics were last read. A key RevenueCat refuses leaves out its own projects only; revenue_sources_get says why. connectionId asks one key."),
        Write<LinkRevenueCatProjectCommand>("revenuecat_project_link", "Links an app (appId) to a RevenueCat project (projectId, and optionally connectionId, from revenuecat_projects_list), or unlinks it with an empty projectId, and queues a read of its metrics. EditContent permission."),
        Write<SyncRevenueCommand>("revenue_sync", "Queues a read of the sales reports (sales and App Store subscriptions, and RevenueCat with every key saved) now; the schedule reads them daily. Returns the job ids."),

        // Marketing
        Read<GetMarketingOverviewQuery>("marketing_get", "How every project of the organization does in a period (days 7, 30, 90, or from and to), side by side and compared with the previous period of the same length: website visits and Google Search clicks, impressions and average position (from the organization's OpenPanel, read once a day), store page views, app downloads (the stores and the own store) and revenue. Not only apps: one row per project put together with marketing_project_save (projectId), and one per app (appId, with its sites) and site (siteId) that belongs to none. Registry packages are not part of marketing; see registries_downloads_get. A figure without a value has no source; it is not zero."),
        Read<GetMarketingProjectQuery>("marketing_project_get", "One row of marketing_get in detail: exactly one of projectId, appId, siteId (a part of a project answers with its project). Its figures and days for the period, and per site the visits and Google Search figures, pages per visit, bounce rate, visit length, and the largest visit sources (a null name is a direct visit), Google searches and search landing pages of the 28 days before the last read."),
        Read<GetMarketingProjectsQuery>("marketing_projects_list", "The marketing projects put together by the organization, and everything one can be made of (parts: kind 1 app, 2 site, with id, name and the project it is in). Sites of an app go with it and are not listed on their own."),
        Read<GetMarketingSourcesQuery>("marketing_sources_get", "The OpenPanel connection (address, client id, state; never the secret) and the marketing sites: app, OpenPanel project, when each was last read, why a read failed, and the latest day with Google Search data (null: Search Console is not connected to the project in OpenPanel). The connection itself is saved in the web app only."),
        Read<GetOpenPanelProjectsQuery>("marketing_openpanel_projects_list", "The projects the organization's OpenPanel client reaches, with the address of each and the marketing site that already uses it (siteId)."),
        Write<SaveMarketingProjectCommand>("marketing_project_save", "Puts apps and sites together as one project of the marketing screen (name, parts: every part as kind and id, from marketing_projects_list), or changes one (projectId; parts replaces the whole list). A part that was in another project leaves it. EditContent permission."),
        Write<RemoveMarketingProjectCommand>("marketing_project_remove", "Takes a marketing project (projectId) apart: its apps and sites stay, each with a row of its own again. No figure is lost. EditContent permission."),
        Write<SaveMarketingSiteCommand>("marketing_site_save", "Adds a marketing site (name, projectId from marketing_openpanel_projects_list, optionally url and appId), or changes one (siteId; send every field, a field left out is cleared). Without appId the site is a project of its own. Another projectId deletes the days read for the old one. A new project is read right away. EditContent permission."),
        Write<RemoveMarketingSiteCommand>("marketing_site_remove", "Removes a marketing site (siteId) and the daily figures storeasy keeps for it. Nothing changes in OpenPanel. EditContent permission."),
        Write<SyncMarketingCommand>("marketing_sync", "Queues a read of every marketing site from OpenPanel now; the schedule reads them daily. Returns the job ids. EditContent permission."),

        // The organization's own store
        Gated(FeatureFlagKeys.OwnStore, Read<GetStorefrontQuery>("own_store_get", "The organization's own Android app store: a public page where people download its APK packages without Google Play. Returns the store (address, open or closed; null until it is created, canCreate says whether this server allows one) and its apps: who sees each (Public, Link, Members), page url, the release people download, downloads in total and in the last 30 days, and waiting: a newer uploaded APK that is not published yet.")),
        Gated(FeatureFlagKeys.OwnStore, Write<SaveStorefrontCommand>("own_store_save", "Creates the own store or changes it: slug (address, 3 to 40 of a-z, 0-9 and hyphens), title, description, isOpen (false: only members of the organization open it). Send every field, a field left out is cleared. Changing slug breaks links already shared. ManageOrganization permission.")),
        Gated(FeatureFlagKeys.OwnStore, Read<GetStorefrontAppQuery>("own_store_app_get", "One app of the own store (storefrontAppId from own_store_get): its page, its releases with downloads, file SHA-256 and signing certificate, and packages: the uploaded APK packages that can be published (sessionId).")),
        Gated(FeatureFlagKeys.OwnStore, Write<SaveStorefrontAppCommand>("own_store_app_save", "Adds an app to the own store (appId; without appId a new app that is in no other store is created with name) or changes its page (storefrontAppId; send name, summary, description and visibility every time). visibility: Public is listed, Link needs the link with its key, Members only signed in members. iconAssetId and screenshotAssetIds are uploaded assets; left out, the images stay. EditContent permission.")),
        Gated(FeatureFlagKeys.OwnStore, Write<RenewStorefrontLinkCommand>("own_store_app_link_renew", "Replaces the key in the link of an own store app (storefrontAppId) with visibility Link; the link shared before stops working. EditContent permission.")),
        Gated(FeatureFlagKeys.OwnStore, Write<RemoveStorefrontAppCommand>("own_store_app_remove", "Removes an app and its releases from the own store (storefrontAppId). The app itself, its uploaded packages and the download figures stay; phones that installed it keep it. ReleaseProduction permission.")),
        Gated(FeatureFlagKeys.OwnStore, Write<PublishStorefrontReleaseCommand>("own_store_release_publish", "Publishes an uploaded APK (sessionId; upload it with artifact_upload to the app first) in the own store; everyone who sees the app downloads it from then on. Refused when the package name differs from the published one, the version code is not higher, the APK is not signed or is signed with another key: phones would not install it as an update. notes: what is new. Ask the user before publishing. ReleaseProduction permission.")),
        Gated(FeatureFlagKeys.OwnStore, Write<UpdateStorefrontReleaseCommand>("own_store_release_update", "Changes the notes of an own store release (releaseId; notes left out keeps them), or offers it for download again (makeCurrent true). Going back to an earlier release reaches new installs only: Android does not install a lower version over a higher one. ReleaseProduction permission.")),
        Gated(FeatureFlagKeys.OwnStore, Write<RemoveStorefrontReleaseCommand>("own_store_release_remove", "Removes a release from the own store (releaseId). When it is the one people download, the app leaves the store page until another release is chosen. ReleaseProduction permission.")),

        Read<GetAppsOverviewQuery>("apps_summary", "One call summary of every app in both stores: state, version, readiness and what is missing."),
        Read<GetAppListQuery>("apps_list", "Lists the organization's apps with their store records (App Store Connect app id, Play package)."),
        Read<GetAppDetailQuery>("apps_get", "Reads one app with its store records, profile and builds summary."),
        Write<SyncAppsCommand>("apps_sync", "Queues a sync of apps and builds from the store connections (a store job)."),
        Write<AddGoogleAppCommand>("apps_add_google", "Adds a Google Play app by package name and checks access with an edit probe."),
        Write<LinkStoreAppCommand>("apps_link_store_record", "Moves a store record to another storeasy app (links the App Store and Play records of one product)."),
        Write<UnlinkStoreAppCommand>("apps_unlink_store_record", "Moves a store record out to its own app."),
        Write<UpdateAppProfileCommand>("apps_profile_update", "Updates the catalog profile of an app (device families, regions, features, SDK, target API) used by the readiness check."),
        Write<SetAppHiddenCommand>("apps_hide", "Hides an app from the apps list and the organization wide overviews; nothing is deleted and sync keeps it hidden.", ("Hidden", true)),
        Write<SetAppHiddenCommand>("apps_unhide", "Shows a hidden app in the apps list again (apps_list with Hidden true lists the hidden ones).", ("Hidden", false)),
        Write<DeleteAppCommand>("apps_delete", "Deletes an app whose store records were all added by id (Chrome Web Store items, Firefox add-ons, winget packages), with those records and their builds; an app with an App Store, Google Play or Microsoft Store record is refused (hide it instead)."),
        Write<SetAppAlertsMutedCommand>("apps_mute_alerts", "Mutes an app's alerts: the live activity board and the notifications to members leave it out; the app stays in the lists, keeps syncing and its records are kept.", ("Muted", true)),
        Write<SetAppAlertsMutedCommand>("apps_unmute_alerts", "Turns a muted app's alerts on again (apps_list shows AlertsMutedDate on muted apps).", ("Muted", false)),
        Write<ReorderAppsCommand>("apps_reorder", "Sets the order of the apps list: the given app ids come first in that order, every other app follows by name (apps_list without a sort shows this order)."),

        // Readiness and compliance
        Read<GetReadinessQuery>("readiness_check", "What blocks a submission of one store record, from one live read of the store and the rules catalog."),
        Read<GetAppComplianceQuery>("compliance_app", "Rules catalog deadlines and their state for one app."),
        Read<GetOrganizationComplianceQuery>("compliance_list", "Rules catalog deadlines across every app of the organization."),
        Read<GetPreReviewListQuery>("pre_reviews_list", "AI pre-review history of one app in one store, newest first: verdict, approval likelihood (an AI estimate), finding counts. Start one in the web app."),
        Read<GetPreReviewDetailQuery>("pre_reviews_get", "Reads one AI pre-review: verdict, approval likelihood, findings with the store guideline and fix, what a reviewer will test at runtime."),

        // Listings and media
        Read<GetListingQuery>("listings_get", "Reads the store listing texts of a store record, per locale."),
        Read<GetListingByFieldQuery>("listings_get_by_field", "Reads one listing field across every locale."),
        Read<GetListingDetailsQuery>("listings_details_get", "Reads the app level details (contact, privacy URL, Play details)."),
        Write<SuggestListingFieldCommand>("listings_suggest", "Suggests one listing text (App Store name, subtitle, description, keywords, promotionalText, whatsNew; Play title, shortDescription, fullDescription) with the organization's AI key, within the catalog limits. Nothing is saved: review it and plan it with listings_plan. Audited with tokens and cost."),
        Plan<PlanListingCommand>("listings_plan", "Plans listing text changes (per locale and field), checked against the catalog limits."),
        Read<GetMediaSetsQuery>("screenshots_sets", "Lists the screenshot and preview sets of a store record with the catalog's required classes.", ("Kind", MediaKind.Screenshot)),
        Plan<PlanMediaSetCommand>("screenshots_plan", "Plans one screenshot set (locale and class): uploads, deletes and order. Files are checked against the catalog.",
                                  [("Kind", MediaKind.Screenshot)], [], [("AssetIds", new McpUploadSpec("files", 1, _imageTypes))]),
        Read<GetMediaSetsQuery>("previews_sets", "Lists the app preview (video) sets of a store record.", ("Kind", MediaKind.Preview)),
        Plan<PlanMediaSetCommand>("previews_plan", "Plans one app preview set (locale and class).",
                                  [("Kind", MediaKind.Preview)], [], [("AssetIds", new McpUploadSpec("files", 1, ".mp4", ".mov", ".m4v"))]),
        Read<GetCategoriesQuery>("categories_get", "Reads the categories of a store record and the store's choices."),
        Write<SuggestCategoriesCommand>("categories_suggest", "Suggests the App Store primary and secondary category from the store's list with the organization's AI key. Nothing is saved: review it and plan it with categories_plan. Audited with tokens and cost."),
        Plan<PlanCategoriesCommand>("categories_plan", "Plans category changes."),
        Read<GetAgeRatingQuery>("age_rating_get", "Reads the age rating answers (including the newest questions)."),
        Plan<PlanAgeRatingCommand>("age_rating_plan", "Plans age rating answers."),
        Read<GetPricingQuery>("pricing_get", "Reads the price schedule and availability."),
        Read<GetPricePointsQuery>("pricing_price_points", "Lists the App Store price points of a territory."),
        Plan<PlanPricingCommand>("pricing_plan", "Plans price and availability changes."),
        Read<GetReviewInfoQuery>("review_info_get", "Reads the App Review contact, demo account (never the password) and notes."),
        Plan<PlanReviewInfoCommand>("review_info_plan", "Plans App Review details; the demo password comes from the saved answers."),

        // Builds and releases
        Read<GetBuildListQuery>("builds_list", "Lists the builds of a store record (processing state, version, Play tracks, TestFlight expiry)."),
        Read<GetBuildDownloadUrlQuery>("builds_download_url", "Returns a short lived (30 minute) download URL of the package (IPA, AAB, APK, MSIX) storeasy keeps for a build; builds_list shows which builds have one (PackageSessionId). Audited."),
        Plan<PlanBuildLinkCommand>("builds_link", "Plans attaching a VALID build to the App Store version."),
        Plan<PlanExportComplianceCommand>("builds_export_compliance", "Plans the export compliance answer of a build."),
        Plan<PlanBundleUploadCommand>("bundle_upload_plan", "Plans uploading an Android App Bundle (an uploaded asset) to Google Play, optionally onto a track. Production needs ReleaseProduction and the typed confirmation on approval.",
                                      [], [], [("AssetId", new McpUploadSpec("file", 4, ".aab"))]),
        Read<GetReleaseOverviewQuery>("releases_get", "Reads versions, release type, phased release and Play tracks."),
        Plan<PlanVersionCreateCommand>("versions_create_plan", "Plans creating a new App Store version (e.g. 1.3.1 after 1.3.0 went live) so builds_link, listings_plan (whatsNew) and submit_for_review have an editable version. Fails when the platform still has an open version or the version is not higher than the latest; approval needs the typed confirmation."),
        Plan<PlanReleaseCommand>("releases_plan", "Plans a release change (release type, phased release, Play track release, countries, notes)."),
        Plan<PlanRolloutCommand>("rollout_plan", "Plans a staged or phased rollout change (fraction, pause, resume, complete)."),
        Read<GetPlayTestersQuery>("testers_get", "Reads the Google Groups of the Play testing tracks."),
        Plan<PlanPlayTestersCommand>("testers_plan", "Plans the Google Groups of a Play testing track."),

        // Saved answers and assisted steps
        Read<GetSavedAnswersQuery>("answers_get", "Reads an app's saved answers (privacy labels, data safety, content rating, review login without the password)."),
        Write<UpdateSavedAnswersCommand>("answers_update", "Updates saved answers of an app (storeasy data, not a store write)."),
        Write<CopySavedAnswersCommand>("answers_copy", "Copies saved answers from another app."),
        Plan<PlanDataSafetyCommand>("data_safety_plan", "Plans sending the Data safety answers to Google Play."),
        Read<GetAssistedStepListQuery>("assisted_steps_list", "Lists the assisted steps (store work without an API) and their state."),
        Read<GetAssistedStepDetailQuery>("assisted_step_get", "Reads one assisted step with its checklist and saved answers."),
        Write<HandOffAssistedStepCommand>("assisted_step_handoff", "Prepares the browser hand off of an assisted step (prompt and links)."),
        Write<CompleteAssistedStepCommand>("assisted_step_complete", "Records an assisted step as done or skipped."),

        // Plans and jobs
        Read<GetChangePlanListQuery>("plans_list", "Lists change plans (pending, approved, applied, rejected, expired)."),
        Read<GetChangePlanDetailQuery>("plans_get", "Reads one change plan with its diff, warnings, store calls and job error."),
        Write<RejectChangePlanCommand>("plans_reject", "Rejects a pending plan with a reason (needs the plan's own permission)."),
        Write<DiscardChangePlanCommand>("plans_discard", "Discards a pending plan without writing anything."),
        Read<GetStoreJobListQuery>("jobs_list", "Lists store jobs, newest first."),
        Read<GetStoreJobDetailQuery>("jobs_get", "Reads one store job with its steps."),
        Write<CancelStoreJobCommand>("jobs_cancel", "Cancels a queued job, or asks a running one to stop at its next step."),

        // Rules, connections, audit, members
        Read<GetRuleCatalogQuery>("rules_catalog", "Version and summary of the store rules catalog."),
        Read<GetRuleListQuery>("rules_list", "Lists catalog rules with filters (store, category, status)."),
        Read<GetRuleDetailQuery>("rules_get", "Reads one catalog rule with its sources."),
        Read<GetStoreConnectionListQuery>("connections_list", "Lists the store connections (read only; secrets are never returned)."),
        Read<GetStoreAuditLogListQuery>("audit_list", "Pages through the organization's audit log."),
        Read<GetMemberListQuery>("members_list", "Lists the organization's members and roles."),

        // Package intake
        Read<GetArtifactSummaryQuery>("artifacts_summary", "The last package of every app and its delivery rules."),
        Read<GetArtifactSessionListQuery>("artifacts_sessions", "Lists package upload sessions (CI, CLI, webhooks, manual)."),
        Read<GetArtifactSessionDetailQuery>("artifacts_session_get", "Reads one upload session: steps, package, checks, delivery target and CI result."),
        Write<DeliverArtifactSessionCommand>("artifacts_deliver_held", "Delivers a held package to its test channel (never production or review)."),
        Write<RedeliverArtifactSessionCommand>("artifacts_redeliver", "Delivers a delivered, failed or held package again to its test channel (never production or review), for example after its draft was deleted in the store. Uses the stored package; a version the store already has is reused where the store allows it."),
        Read<GetDeliveryRulesQuery>("delivery_rules_get", "Reads the delivery rules of an app."),

        // Reviews
        Read<GetReviewListQuery>("reviews_list", "The review inbox of every app (App Store and Google Play), newest first."),
        Write<SyncReviewsCommand>("reviews_sync", "Reads new reviews now (a store job per store record)."),
        Write<MarkReviewsReadCommand>("reviews_mark_read", "Marks reviews read or unread for the caller."),
        Write<SaveReviewReplyDraftCommand>("reviews_reply_draft", "Saves a reply draft for a review; nothing goes to the store. A member publishes it (or reviews_reply)."),
        Write<ReplyToReviewCommand>("reviews_reply", "Publishes (or replaces) the reply of a review as a store job (ReplyReviews permission). Google Play 350, App Store 5,970 characters."),
        Read<GetSavedReplyListQuery>("reviews_saved_replies", "Lists the saved replies (optionally for a locale or app)."),
        Write<CreateSavedReplyCommand>("reviews_saved_reply_create", "Adds a saved reply."),
        Write<UpdateSavedReplyCommand>("reviews_saved_reply_update", "Changes a saved reply."),
        Write<DeleteSavedReplyCommand>("reviews_saved_reply_delete", "Removes a saved reply."),

        // Store page performance (ASO conversion analytics)
        Read<GetStoreMetricsQuery>("aso_metrics_get", "Store page performance of one app from storeasy's daily rows: impressions (App Store), page views, downloads, redownloads (App Store) and conversion rate (downloads / page views), totals with the change against the previous period, daily series and breakdowns by traffic source, country and store. Filters: store, country, source; range: from/to or days (default the last 30 days ending yesterday)."),
        Read<GetStoreMetricsSummaryQuery>("aso_metrics_summary", "Store page performance of every app of the organization over a date range, with the change against the previous period."),
        Read<GetDownloadTotalsQuery>("aso_downloads_total", "Downloads over all time: every app together, app by app and store by store (the organization's own store has no store name). Complete says whether the store's whole history is counted, Since from which day on."),
        Read<GetStoreMetricFeedsQuery>("aso_metrics_feeds", "Per store record of an app: whether metrics arrive, the last read, how far the data goes and what to set up (App Store analytics reports, Play reports bucket, a missing role)."),
        Write<SyncStoreMetricsCommand>("aso_metrics_sync", "Reads the store page metrics now (a read only store job per store record; they are also read daily)."),
        Write<EnableAppleAnalyticsCommand>("aso_analytics_enable", "Asks App Store Connect to start the ONGOING analytics reports of an App Store record (ManageConnections permission; the API key needs the Admin role). A one time store write: needs confirm: true. The first data arrives one or two days later."),

        // Rejections
        Read<GetRejectionCaseListQuery>("rejections_list", "Pages through the rejection cases, newest first."),
        Read<GetRejectionCaseDetailQuery>("rejections_get", "Reads one rejection case: text, checklist, reply draft and timeline."),
        Read<GetRejectionHistoryQuery>("rejections_history", "Submission history of an app with its rejection cases."),
        Write<OpenRejectionCaseCommand>("rejections_open_case", "Opens a rejection case by hand (when no webhook or sync reported it)."),
        Write<UpdateRejectionTextCommand>("rejections_paste_text", "Saves the Resolution Center text of a case; the cited guidelines become checklist items."),
        Write<UpdateRejectionChecklistCommand>("rejections_checklist_update", "Replaces the checklist of a case (items, statuses, assignees)."),
        Write<UpdateRejectionReplyDraftCommand>("rejections_reply_draft", "Saves the Resolution Center reply draft (storeasy never sends it; the API cannot)."),
        Write<MarkRejectionReplySentCommand>("rejections_mark_reply_sent", "Records that the reply was sent in the Resolution Center."),
        Write<CloseRejectionCaseCommand>("rejections_close", "Closes a case by hand."),

        // TestFlight
        Read<GetBetaGroupListQuery>("testflight_groups", "Lists the TestFlight beta groups of an App Store record."),
        Read<GetBetaTesterListQuery>("testflight_testers", "Pages through the TestFlight testers (optionally of one group)."),
        Read<GetBetaBuildListQuery>("testflight_builds", "Lists the TestFlight builds with expiry, beta review state and groups."),
        Read<GetBetaLocalizationListQuery>("testflight_localizations", "Lists the beta app descriptions and feedback e-mails per language."),
        Write<SyncTestFlightCommand>("testflight_sync", "Reads TestFlight groups, testers, builds and texts now (a store job)."),
        Write<CreateBetaGroupCommand>("testflight_group_create", "Creates a beta group (a store job)."),
        Write<UpdateBetaGroupCommand>("testflight_group_update", "Renames a beta group or changes its public link."),
        Write<UpdateBetaGroupTestersCommand>("testflight_testers_update", "Invites testers to a beta group by e-mail or removes them."),
        Write<UpdateBetaGroupBuildsCommand>("testflight_add_build", "Adds builds to (or removes them from) a beta group."),
        Write<UpdateWhatToTestCommand>("testflight_what_to_test", "Writes the What to Test text of a build in one language."),
        Write<UpdateBetaLocalizationCommand>("testflight_localization_update", "Writes the beta app description, feedback e-mail and links of one language."),
        Write<SubmitBetaReviewCommand>("testflight_beta_review", "Submits a build to TestFlight beta app review. Needs confirm: true and confirmVersion equal to the build's \"version (build)\" text."),

        // ASO keywords
        Write<ResearchAsoKeywordsCommand>("aso_keywords_research", "Queues the measurement of up to 20 search keywords for one app in one store and country (ISO code) as a store job and returns the job id at once (store requests are paced: about 15 seconds per new keyword, measurements younger than a day are reused). Read the result with aso_keywords_research_result. It gives estimated popularity 0 to 100 from the store's autocomplete, difficulty 0 to 100 from the top ten results' ratings, competing apps, top ten competitors, the app's current rank and an opportunity score. Scores are data based estimates, not AI. App Store and Google Play; not Microsoft Store."),
        Read<GetAsoKeywordResearchQuery>("aso_keywords_research_result", "Reads a keyword research job of an app in one store (jobId from aso_keywords_research; the app's latest research when empty): status, keywords measured so far of the total, the error when it failed and, once it succeeded, every keyword's popularity, difficulty, opportunity, competing apps, current rank, top competitors and whether it is tracked. Call again while the job is queued or running."),
        Read<GetAsoKeywordSeedsQuery>("aso_keywords_seeds", "Keyword candidates for research from data: the app's listing (name, subtitle, keywords field, description terms), words shared by competitors' names and the store's search suggestions. Measure them with aso_keywords_research."),
        Write<SuggestAsoKeywordSeedsCommand>("aso_keywords_ideas", "Keyword ideas grouped by theme from the organization's AI key, as candidates only (no scores). Measure them with aso_keywords_research. Audited with tokens and cost."),
        Write<TrackAsoKeywordsCommand>("aso_keywords_track", "Starts or resumes daily rank tracking of keywords for one app, store and country, optionally with competitors' ranks. A keyword tracked before keeps its history. Limited per organization; Google Play only when the server enabled it."),
        Write<UntrackAsoKeywordsCommand>("aso_keywords_untrack", "Stops daily rank tracking of keywords by tracking id; their rank history is kept."),
        Read<GetAsoTrackedKeywordsQuery>("aso_keywords_tracked", "Tracked keywords of one app in one store: current rank, change over 1, 7 and 30 days, the last 30 days and the latest popularity and difficulty."),
        Read<GetAsoKeywordRanksQuery>("aso_keywords_ranks", "Daily rank history of one tracked keyword (null rank means not in the results read; unchecked days are marked), followed competitors' histories and the latest top ten."),
        Read<GetAsoKeywordCoverageQuery>("aso_keywords_coverage", "Apple keywords field helper per listing language: which tracked keywords the name, subtitle and keywords field cover, missing and repeated words, characters left of 100."),

        // Before and after impact of store changes
        Read<GetAsoImpactEventsQuery>("aso_impact_events", "Changes of one app that may have moved its store page metrics, newest first: applied change plans of the store page (listing texts with locales and fields, screenshots, icon, previews, price, category) and versions that went live, each with the UTC day it took effect (the store's live day when known; plans written to a version not live yet are marked awaiting release). Range: from/to or days (default 180)."),
        Read<GetAsoImpactQuery>("aso_impact_get", "Before and after report of one change (eventId from aso_impact_events): equal windows (windowDays 7, 14 or 28, default 14) before the effect day and after a gap (gapDays, default 2: the effect day and the next are skipped). Impressions, page views and downloads as daily averages over matching weekdays, conversion rate with a two proportion z-test (signal InsufficientData below 100 page views a window), tracked keyword ranks (average, top 10, per keyword change) and other changes inside the windows (confounders). Filters: country, source."),
        Read<GetAsoImpactRecentQuery>("aso_impact_recent", "The impact of the organization's recent changes (default the last 60 days, at most 50): page views, downloads and conversion rate before and after, the conversion signal and whether another change confounds it."),

        // Microsoft Store
        Write<AddMsProductCommand>("ms_product_add", "Adds an MSI/EXE product by its Store id (MSIX apps come with the sync)."),
        Read<GetMsProductDetailQuery>("ms_product_get", "Reads a Microsoft Store product: flags, active submission, Partner Center rules and assisted steps."),
        Read<GetMsContentQuery>("ms_content_get", "Reads the current Microsoft Store content of a product, flight or add-on (listings, images, packages, pricing, rollout)."),
        Plan<ApplyMsChangeCommand>("ms_change_plan", "Plans one Microsoft Store change (listings, images, MSIX packages of the app or a flight, pricing, installers, rollout, new flight or add-on, add-on content, discard a draft, re-create a draft). A draft that was changed or made in Partner Center blocks the other changes and ms_submit: plan Kind RecreateDraft, which deletes it and creates it again with its content (Recreate chooses the parts and the packages to remove); the diff shows what is kept, uploaded again, removed and lost.", [], ["BaseHash"], []),
        Read<GetMsSubmissionListQuery>("ms_submissions_list", "Lists the Microsoft Store submissions storeasy knows for a product, with status history."),
        Read<GetMsSavedDraftListQuery>("ms_saved_drafts_list", "Lists the Microsoft Store drafts storeasy saved before a RecreateDraft change deleted them, with how far the re-creation got."),
        Read<GetMsSavedDraftDetailQuery>("ms_saved_draft_get", "Reads the content of one saved Microsoft Store draft (EditContent permission): listings, images, packages, price and the whole submission as JSON."),
        Read<GetMsFlightListQuery>("ms_flights_list", "Lists the package flights of an MSIX app."),
        Write<SaveMsFlightGroupCommand>("ms_flight_group_save", "Records the name of a Partner Center flight group (groups are made in Partner Center)."),
        Read<GetMsAddonListQuery>("ms_addons_list", "Lists the add-ons of an MSIX app."),
        Read<GetMsInstallerPackageListQuery>("ms_installer_packages", "Lists the installer packages of an MSI/EXE product with the Authenticode check result."),
        Write<CheckMsInstallerCommand>("ms_installer_check", "Queues the Authenticode check of an MSI/EXE product's installers."),
        // winget (microsoft/winget-pkgs pull requests)
        Write<AddWingetPackageCommand>("winget_package_add", "Adds a winget package by its package identifier (Publisher.Package) to a new or an existing app (appId) and queues its sync; winget has no API that lists a publisher's packages."),
        Read<GetWingetPackageQuery>("winget_package_get", "Reads a winget package as the last sync saw it: versions in winget-pkgs, names, locales, schema version, pull requests with their review state, and the app's Microsoft Store MSI/EXE installers a new version can start from."),
        Read<GetWingetManifestQuery>("winget_manifest_get", "Reads the manifests of one version (default the latest) live from winget-pkgs: listing texts per locale, installers, the YAML files and storeasy's schema and policy checks."),
        Plan<PlanWingetChangeCommand>("winget_change_plan", "Plans a winget pull request: a new version (installers given or fromMicrosoftStore, release notes in locales) or locale text edits of an existing version. The manifests are built from the latest version's, checked against the schema and the winget-pkgs policies, and shown in full; approving the plan downloads the installers for their SHA256, pushes a branch to the fork and opens the pull request. The merge by the winget moderators publishes the version."),
        Read<GetWingetPullRequestListQuery>("winget_pull_requests", "Lists the pull requests of a winget package with their review state (validating, validation failed, needs author feedback, validation completed, approved, published, closed), labels, check runs and bot comments."),
        Write<SyncWingetCommand>("winget_sync", "Queues a sync of one winget package: versions, manifests and the review state of its pull requests."),

        // Chrome Web Store (Chrome Web Store API v2)
        Write<AddChromeItemCommand>("chrome_item_add", "Adds a Chrome Web Store item by its extension id (32 letters a to p) to a new or an existing app (appId) and queues its sync; the API cannot list a publisher's items or create one."),
        Read<GetChromeItemQuery>("chrome_item_get", "Reads a Chrome Web Store item as the last sync saw it: published and submitted revision (state, version, deploy percentage), last upload, policy flags (warned, taken down), rating, weekly users, state history, and the extension ZIP packages intake received for the app with their manifest checks."),
        Plan<PlanChromeChangeCommand>("chrome_change_plan", "Plans a Chrome Web Store write: kind Publish uploads an intake package (sessionId) and submits the item (staged, deployPercentage, skipReview), PublishStaged publishes an approved staged revision, DeployPercentage raises the published revision's rollout (items over 10,000 weekly users), CancelSubmission cancels the pending one, Rollback republishes an earlier package (targetVersion, newVersion, reason). The live status is read and the manifest checks (Manifest V3, version higher than published) run first. The store listing, visibility and privacy practices have no API: they are assisted steps."),
        Write<SyncChromeCommand>("chrome_sync", "Queues a sync of one Chrome Web Store item: status, rating summary and weekly users."),
        // Firefox Add-ons (addons.mozilla.org API v5)
        Write<AddFirefoxAddonCommand>("firefox_addon_add", "Adds one Firefox add-on by its AMO id, guid or slug to a new or an existing app (appId) and queues its sync; apps_sync adds every add-on of the account on its own."),
        Read<GetFirefoxAddonQuery>("firefox_addon_get", "Reads a Firefox add-on: status (approved, awaiting review, disabled), listed and unlisted versions with their review status, rating, daily users, weekly downloads, state history, a live read of the listing per locale, categories, previews and icon, and the .xpi packages intake received for the app with their manifest checks."),
        Plan<PlanFirefoxChangeCommand>("firefox_change_plan", "Plans a Firefox Add-ons write: kind Listing (listing values per field and locale: Name, Summary, Description, Homepage, SupportUrl, SupportEmail; categories), Version (an .xpi intake session, channel Listed or Unlisted, releaseNotes per locale, approvalNotes, license, compatibility, sourceAssetId for minified code), Previews (addPreviewAssetIds, deletePreviewIds), Icon (iconAssetId), ReleaseNotes (version, releaseNotes). The add-on is read live and the checks run first (version higher than every version, gecko id matches the add-on, Manifest V2 or V3, data collection declaration, limits)."),
        Write<SyncFirefoxCommand>("firefox_sync", "Queues a sync of one Firefox add-on: status, versions and their review status, rating and users."),
        // Package registries (npm, NuGet, PyPI, crates.io public APIs; storeasy watches packages and never publishes them)
        Gated(FeatureFlagKeys.Registries, Read<GetTrackedPackageListQuery>("registries_packages_list", "Lists the tracked packages (npm, NuGet, PyPI, crates.io) with their latest version, publish date, the CI run that published it (from provenance), provenance, source repository and number of open alerts. Filter by registry (Npm, NuGet, PyPI, Crates) or appId.")),
        Gated(FeatureFlagKeys.Registries, Read<GetTrackedPackageQuery>("registries_package_get", "Reads one tracked package: every version (published date, yanked, unlisted, deprecated, provenance and CI run) and its alerts, open first.")),
        Gated(FeatureFlagKeys.Registries, Read<GetPackageAlertListQuery>("registries_alerts_list", "Lists the package alerts of the organization: Deprecated, Yanked, NoProvenance (not raised for NuGet, which has no provenance) and Advisory (OSV.dev, with id, severity and link). Open ones only unless includeResolved.")),
        Gated(FeatureFlagKeys.Registries, Write<AddTrackedPackageCommand>("registries_package_add", "Starts tracking a package by registry and name (checked against the registry's naming rules and its public API), optionally linked to an app (appId), and queues its first sync. No registry token is asked or stored.")),
        Gated(FeatureFlagKeys.Registries, Write<RemoveTrackedPackageCommand>("registries_package_remove", "Stops tracking a package and deletes its versions and alerts in storeasy; nothing changes on the registry.")),
        Gated(FeatureFlagKeys.Registries, Write<SyncTrackedPackageCommand>("registries_package_sync", "Queues a sync of one tracked package (trackedPackageId) or of every package now; the schedule syncs every package every six hours.")),
        Gated(FeatureFlagKeys.Registries, Read<GetPackageSetupQuery>("registries_setup_get", "Reads the trusted publishing wizard of a tracked package: which CI providers the registry accepts (none for Maven Central and Packagist), the registry settings page and the values to fill in, the ready to copy CI file as text (OIDC, provenance where the registry records it) and whether the latest release came from the expected repository and workflow. Pass provider, repository, workflow, environment and registryUser to preview without saving.")),
        Gated(FeatureFlagKeys.Registries, Write<SavePackageSetupCommand>("registries_setup_save", "Saves the trusted publishing setup of a tracked package in storeasy (provider GitHubActions or GitLabCi, repository owner/repo, workflow file, optional environment and NuGet registryUser), or clears it with no provider. Every sync then raises a PublisherMismatch alert when a release comes from elsewhere. Nothing is written to the registry or the repository; the CI file is returned as text.")),
        Gated(FeatureFlagKeys.Registries, Read<GetTokenReminderListQuery>("registries_reminders_list", "Lists the registry token reminders (label, registry, where the token is used, expiry date, days left, warning stage). Tokens are never stored.")),
        Gated(FeatureFlagKeys.Registries, Write<SaveTokenReminderCommand>("registries_reminder_save", "Adds (no id) or changes a registry token reminder: label, registry, usedIn (for example the CI secret name), expiryDate, optional trackedPackageId. Never send the token: a value that looks like one is refused. storeasy warns 14 and 3 days before and on the expiry date.")),
        Gated(FeatureFlagKeys.Registries, Write<RemoveTokenReminderCommand>("registries_reminder_remove", "Removes a registry token reminder and its alerts.")),
        Gated(FeatureFlagKeys.Registries, Read<GetPackageDownloadsQuery>("registries_downloads_get", "Reads the downloads and usage of a tracked package: all time total, the recent window (30 days, 90 on crates.io), likes and pub.dev points, a daily series (the registry's daily counts on npm, PyPI and crates.io, elsewhere the growth of the daily total snapshots) and per version counts (all time, or the last 7 days on npm). Maven Central publishes none.")),
        Gated(FeatureFlagKeys.Registries, Read<GetPackageListingQuery>("registries_listing_get", "Reads a tracked package's page on its registry live (description, README as text, keywords, license, home page, repository, authors, icon) with readiness checks. No registry has an API to edit it: it ships with the next release (Packagist reads composer.json from the repository).")),
        Gated(FeatureFlagKeys.Registries, Read<GetPackageGroupListQuery>("registries_groups_list", "Lists the package groups: each member's latest version and release date, which members are behind the group's highest version, and open alerts.")),
        Gated(FeatureFlagKeys.Registries, Read<GetPackageGroupSuggestionsQuery>("registries_groups_suggest", "Suggests package groups from tracked packages without a group that share a source repository.")),
        Gated(FeatureFlagKeys.Registries, Write<SavePackageGroupCommand>("registries_group_save", "Adds (no id) or changes a package group in storeasy: name and member trackedPackageIds (a package moves out of any other group). Nothing changes on a registry.")),
        Gated(FeatureFlagKeys.Registries, Write<RemovePackageGroupCommand>("registries_group_remove", "Removes a package group in storeasy; its packages stay tracked.")),
        Gated(FeatureFlagKeys.EasBuilds, Read<GetEasProjectListQuery>("eas_projects_list", "Lists the EAS projects the organization's Expo token can see (id, account, slug, name, the GitHub repository linked on expo.dev, the bundle id or package name of the latest build). With appId the best matches for that app come first (match 3: bundle id or package name, 2: name) and linkedAppId shows a project already linked.")),
        Gated(FeatureFlagKeys.EasBuilds, Write<LinkEasProjectCommand>("eas_project_link", "Links a storeasy app (appId) to an EAS project (projectId from eas_projects_list), or unlinks it with an empty projectId, and queues a read of its builds. EditContent permission.")),
        Gated(FeatureFlagKeys.EasBuilds, Read<GetEasAppQuery>("eas_builds_list", "Reads an app's EAS project link and its recent builds, newest first: storeasy id, Expo build id, platform, state (Requested, New, InQueue, InProgress, PendingCancel, Finished, Errored, Canceled, NotStarted), profile, git ref and commit, app version and build number, who started it, the expo.dev page, logs and package links, dates and error.")),
        Gated(FeatureFlagKeys.EasBuilds, Read<GetEasBuildQuery>("eas_build_get", "Reads one EAS build by its storeasy id (as eas_build_start and eas_builds_list return it); the schedule refreshes running builds every two minutes.")),
        Gated(FeatureFlagKeys.EasBuilds, Read<GetEasProfilesQuery>("eas_build_profiles", "Lists the build profiles to start a build with: from eas.json in the project's GitHub repository (at gitRef, else the default branch) when the organization's GitHub token can read it, otherwise development, preview and production.")),
        Gated(FeatureFlagKeys.EasBuilds, Read<GetEasUsageQuery>("eas_usage_get", "Reads how much of the EAS builds included in the plan is used in this billing period, for the Expo account owning the app's EAS project (appId): state (Unknown, Available, AlmostUsedUp from 80 percent, UsedUp), used, limit and percent, the unit (Builds, or CreditCents: US cents of the plan's build credit), values per platform when the plan has platform limits, builds not counted yet, the cost beyond the plan in US cents and resetDate. blockPaidBuilds tells whether the organization refuses builds that would be charged; overLimit lists the platform choices (Ios, Android, All) eas_build_start would refuse for that, uncertain those it only starts with acknowledgeUnknownUsage. refresh true asks Expo again instead of using a value up to a minute old.")),
        Gated(FeatureFlagKeys.EasBuilds, Read<GetEasPreflightQuery>("eas_preflight_get", "Checks an iOS build before it starts (appId, profile, optional gitRef), read only: the entitlements a static app config (app.json) and known config plugins ask for against the App ID's capabilities in App Store Connect and the provisioning profile and certificate EAS holds. findings carry blocking (a certain problem: eas_build_start refuses the build) or a warning, what is wrong, the fix and a link. Sources that cannot be read, and dynamic configs (app.config.ts), are reported as warnings; nothing is executed or changed.")),
        Gated(FeatureFlagKeys.EasBuilds, Write<CancelEasBuildCommand>("eas_build_cancel", "Cancels a queued or running EAS build (storeasy id). ReleaseTest permission; audited.")),
        Gated(FeatureFlagKeys.EasBuilds, Write<SendEasBuildToIntakeCommand>("eas_build_send_to_intake", "Hands a finished EAS build's package (IPA, AAB, APK; not simulator builds) to the build intake by storeasy id; the app's delivery rule then takes it to TestFlight or a Play test track as for any upload. ReleaseTest permission; audited.")),
        Gated(FeatureFlagKeys.EasBuilds, Write<SyncEasBuildsCommand>("eas_builds_sync", "Queues a read of the recent EAS builds of one app (appId) or every linked app, including builds started with eas-cli. Returns the job id.")),
        Gated(FeatureFlagKeys.EasBuilds, Write<SaveEasChainCommand>("eas_chain_save", "Saves an app's defaults of what happens after an EAS build finished: chain.afterBuild None, Intake (the build intake and the app's delivery rule) or Submit (EAS Submit; for Android chain.submitTrack internal, alpha, beta or production and chain.submitReleaseStatus COMPLETED, DRAFT, IN_PROGRESS or HALTED), and chain.prepareReviewPlan (once the build reached its test channel the App Store review plans or the Play production plan are prepared and left pending; never approved). eas_build_start can override them per build.")),
        Gated(FeatureFlagKeys.EasBuilds, Read<GetEasSubmissionListQuery>("eas_submissions_list", "Lists the EAS Submit submissions of an app (appId), newest first: storeasy id, Expo submission id, build, platform, state (AwaitingBuild, InQueue, InProgress, Finished, Errored, Canceled), Play track and release status, whether a build's after build option started it, logs and error.")),
        Gated(FeatureFlagKeys.EasBuilds, Read<GetEasSubmissionQuery>("eas_submission_get", "Reads one EAS Submit submission by its storeasy id (as eas_submit_start returns it); the schedule refreshes running submissions every two minutes.")),
        Gated(FeatureFlagKeys.Registries, Read<GetReleaseSettingsQuery>("registries_release_settings_get", "Reads how a tracked package (trackedPackageId) or a group (packageGroupId) is released through its repository's CI: repository, branch, trigger (VersionBump, Tag, VersionBumpAndTag, Dispatch), version files, tag pattern, workflow and dispatch inputs, the problems of the settings, the current version and the next version suggestions (patch, minor, major, prerelease). A package without its own settings uses its group's.")),
        Gated(FeatureFlagKeys.Registries, Write<SaveReleaseSettingsCommand>("registries_release_settings_save", "Saves or clears (no settings) the release settings of a tracked package or a group in storeasy: repository owner/repo, branch, trigger, versionFiles (path and format MsBuild, PackageJson, Toml, Ruby, Pom, PlainText), tagPattern with {version}, workflow file and dispatch input names. Nothing is written to the repository.")),
        Gated(FeatureFlagKeys.Registries, Read<DetectReleaseSettingsQuery>("registries_release_detect", "Suggests release settings from the repository's workflow files (read with the organization's GitHub token): tag patterns, version bump paths and dispatch inputs of the workflows that publish to the package's registry.")),
        Gated(FeatureFlagKeys.Registries, Write<PlanRegistryReleaseCommand>("registries_release_plan", "Plans a release of a tracked package or a group at a version: checks the version for each registry and against the current one, reads the version files on the branch and returns the exact line changes, the tag and the dispatch inputs. The apply job commits the bump, creates the tag or dispatches the workflow; storeasy then follows the CI run until the registries show the version." + " Returns a registry plan (id, confirmText and the exact changes); nothing is written until registries_plan_approve with the plan id.")),
        Gated(FeatureFlagKeys.Registries, Write<PlanRegistryOperationCommand>("registries_operation_plan", "Plans a registry operation on a known version of a tracked package with the organization's stored registry key: Unlist or Relist (NuGet), Deprecate with a message, Undeprecate or DistTag with the tag name as argument (npm), Yank or Unyank (crates.io), Yank (RubyGems). PyPI yanks, Packagist abandons and NuGet deprecations have no API: do them on the registry's site." + " Returns a registry plan (id, confirmText and the exact changes); nothing is written until registries_plan_approve with the plan id.")),
        Gated(FeatureFlagKeys.Registries, Read<GetRegistryPlanListQuery>("registries_plans_list", "Lists the registry plans (releases and operations) of the organization, a package or a group: status, version, tag, the CI run and the release progress (Following, Published, Failed, TimedOut).")),
        Gated(FeatureFlagKeys.Registries, Read<GetRegistryPlanQuery>("registries_plan_get", "Reads one registry plan: its confirmText, the exact file changes with their base sha, the tag or dispatch inputs, the commit, the CI run link and status, and the error of a failed plan.")),
        Gated(FeatureFlagKeys.Registries, Write<RejectRegistryPlanCommand>("registries_plan_reject", "Rejects a pending registry plan (needs the plan's permission); nothing is written.")),

        // Subscriptions, in-app purchases and purchase settings
        Read<GetSubscriptionGroupsQuery>("subscriptions_groups", "Lists the subscription groups and subscriptions (App Store) or subscriptions and base plans (Play) of a store record."),
        Read<GetSubscriptionDetailQuery>("subscriptions_get", "Reads one subscription with its localizations, availability and review state."),
        Read<GetSubscriptionOffersQuery>("subscriptions_offers", "Lists the introductory, promotional and win-back offers of a subscription."),
        Read<GetSubscriptionPricesQuery>("subscriptions_prices", "Pages through the prices of a subscription per territory, with pending changes."),
        Read<GetSubscriptionPricePointsQuery>("subscriptions_price_points", "Lists the price points of a subscription in a territory."),
        Read<ConvertSubscriptionPricesQuery>("subscriptions_prices_convert", "Converts one price into every territory with the store's equalization."),
        Plan<PlanSubscriptionChangesCommand>("subscriptions_plan", "Plans subscription changes (groups, subscriptions, localizations, prices, offers, availability)."),
        Write<SyncStoreProductsCommand>("products_sync", "Reads the subscriptions and in-app purchases of a store record now (a store job)."),
        Read<GetIapListQuery>("iap_list", "Pages through the in-app purchases (one time products) of a store record."),
        Read<GetIapDetailQuery>("iap_get", "Reads one in-app purchase with its localizations, availability and review state."),
        Read<GetIapPricesQuery>("iap_prices", "Pages through the prices of an in-app purchase per territory."),
        Read<GetIapPricePointsQuery>("iap_price_points", "Lists the price points of an in-app purchase in a territory."),
        Plan<PlanIapChangesCommand>("iap_plan", "Plans in-app purchase changes (products, localizations, prices, availability)."),
        Read<GetSandboxTesterListQuery>("sandbox_testers_list", "Lists the App Store sandbox testers."),
        Plan<PlanSandboxTestersCommand>("sandbox_testers_plan", "Plans sandbox tester changes."),
        Read<GetServerNotificationsQuery>("server_notifications_get", "Reads the App Store server notification URLs and version."),
        Plan<PlanServerNotificationsCommand>("server_notifications_plan", "Plans the App Store server notification URLs (ManageWebhooks permission to apply)."),

        // Store listing experiments and custom product pages
        Read<GetAsoExperimentOverviewQuery>("aso_experiments_list", "Lists the store listing experiments and custom pages of an app (App Store product page optimization and custom product pages, Play experiments and custom listings) with their state, and what each store supports: App Store through the API, Play as an assisted step (the Play API has none), Microsoft Store not at all."),
        Read<GetAsoExperimentDetailQuery>("aso_experiment_get", "Reads one experiment or custom page record: variants (what each changes per locale), store state, dates, links (custom product page URL with ppid), timeline, the writes that can be planned now and, for Play, the Play Console checklist."),
        Write<SaveAsoExperimentCommand>("aso_experiment_save", "Creates (Id null) or edits a draft record: kind, name, traffic proportion, up to 3 treatments with an alternate icon name and screenshot/preview asset ids per locale (from uploads or mockups_export_manifest), or a custom page's promotional texts. Nothing is written to a store."),
        Plan<PlanAsoExperimentCommand>("aso_experiment_plan", "Plans an App Store experiment or custom product page write: Push (create or update with treatments and media), Submit (for App Review, alone or WithVersion), Start, Stop, ApplyWinner (writes the winner's media to the editable app version). Start, Stop and ApplyWinner need the production release permission, Submit the submit permission; all but Push need the typed confirmation (app name and experiment name)."),
        Write<RecordAsoExperimentResultCommand>("aso_experiment_result", "Records the result of an experiment (summary, winner, results link) and, for Play records run in Play Console, their state, start and end."),
        Write<UpdateAsoExperimentChecklistCommand>("aso_experiment_checklist", "Saves the done items of a Play record's Play Console checklist."),
        Read<GetAsoExperimentExportQuery>("aso_experiment_export", "Download links of a record's variant files and its localized texts, to set a Play experiment or custom listing up in Play Console."),
        Write<SyncAsoExperimentsCommand>("aso_experiments_sync", "Reads an App Store record's experiments and custom product pages now (a store job); ones made in App Store Connect get a record."),

        // Studio
        Read<GetMockupTemplateListQuery>("mockups_templates_list", "Lists the mockup templates of the organization."),
        Read<GetMockupTemplateDetailQuery>("mockups_template_get", "Reads one mockup template with its spec and captions."),
        Read<GetMockupStarterTemplatesQuery>("mockups_starter_templates", "Lists the starter templates a new template can start from."),
        Read<GetMockupFramesQuery>("mockups_frames", "Lists the device frames."),
        Write<CreateMockupTemplateCommand>("mockups_template_create", "Creates a mockup template (storeasy data)."),
        Write<UpdateMockupTemplateCommand>("mockups_template_update", "Updates a mockup template (storeasy data)."),
        Write<SaveMockupCaptionsCommand>("mockups_captions_save", "Saves the captions of a template per locale and slot."),
        Write<SuggestMockupCaptionsCommand>("mockups_captions_suggest", "Suggests caption translations for a template."),
        Read<RenderMockupPreviewQuery>("mockups_preview", "Renders a preview of a template slot (returns a short lived image URL)."),
        Read<GetMockupExportPlanQuery>("mockups_export_plan", "Shows what an export would render: classes, locales, sizes and image count."),
        Write<ExportMockupsCommand>("mockups_export", "Queues a mockup export job that renders and stores the images (no store write). Returns the job id."),
        Read<GetMockupExportManifestQuery>("mockups_export_manifest", "Reads the manifest of a finished export job (asset ids by store, class and locale)."),
    ];

    /// <summary>
    /// The tool behind a feature flag: while the flag is off a call answers <c>FeatureDisabled</c> like the REST endpoint.
    /// </summary>
    private static McpToolDefinition Gated(string featureFlag, McpToolDefinition tool) => new()
    {
        Name = tool.Name,
        Description = tool.Description,
        Kind = tool.Kind,
        RequestType = tool.RequestType,
        Fixed = tool.Fixed,
        Hidden = tool.Hidden,
        Uploads = tool.Uploads,
        Schema = tool.Schema,
        Handler = tool.Handler,
        FeatureFlag = featureFlag,
    };

    private static McpToolDefinition Read<TRequest>(string name, string description, params (string Property, object Value)[] fixedValues)
        => Define(typeof(TRequest), name, description, McpToolKind.Read, fixedValues, [], []);

    private static McpToolDefinition Write<TRequest>(string name, string description, params (string Property, object Value)[] fixedValues)
        => Define(typeof(TRequest), name, description, McpToolKind.Write, fixedValues, [], []);

    private static McpToolDefinition Plan<TRequest>(string name, string description)
        => Plan<TRequest>(name, description, [], [], []);

    private static McpToolDefinition Plan<TRequest>(string name,
                                                    string description,
                                                    (string Property, object Value)[] fixedValues,
                                                    string[] hidden,
                                                    (string Property, McpUploadSpec Spec)[] uploads)
    {
        return Define(typeof(TRequest), name, description + _planNote, McpToolKind.Plan, [.. fixedValues, ("DryRun", true)], [.. hidden, "Confirm"], uploads);
    }

    private static McpToolDefinition Define(Type type, string name, string description, McpToolKind kind, (string Property, object Value)[] fixedValues, string[] hidden, (string Property, McpUploadSpec Spec)[] uploads) => new()
    {
        Name = name,
        Description = description,
        Kind = kind,
        RequestType = type,
        Fixed = fixedValues.Where(f => type.GetProperty(f.Property) != null).ToDictionary(f => f.Property, f => f.Value),
        Hidden = [.. hidden.Where(h => type.GetProperty(h) != null)],
        Uploads = uploads.ToDictionary(u => u.Property, u => u.Spec),
    };
}
