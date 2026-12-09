using System.ComponentModel;

namespace Storeasy.Domain.Enums;

/// <summary>
/// What a change plan changes in a store.
/// </summary>
public enum ChangePlanKind : byte
{
    /// <summary>
    /// Store listing texts (app info and version localizations, Play listings).
    /// </summary>
    [Description("Store listing texts")]
    Listing = 1,

    /// <summary>
    /// Play app details (contact e-mail, phone, website, default language).
    /// </summary>
    [Description("App details")]
    Details = 2,

    /// <summary>
    /// Categories, copyright and content rights declaration.
    /// </summary>
    [Description("Categories and rights")]
    Categories = 3,

    /// <summary>
    /// Age rating declaration.
    /// </summary>
    [Description("Age rating")]
    AgeRating = 4,

    /// <summary>
    /// Base price and territory availability.
    /// </summary>
    [Description("Pricing and availability")]
    Pricing = 5,

    /// <summary>
    /// Screenshot sets (Apple) and graphics (Play).
    /// </summary>
    [Description("Screenshots and graphics")]
    Screenshots = 6,

    /// <summary>
    /// App preview videos.
    /// </summary>
    [Description("App previews")]
    Previews = 7,

    /// <summary>
    /// App Review contact, demo account and notes.
    /// </summary>
    [Description("Review information")]
    ReviewInfo = 8,

    /// <summary>
    /// Attaching a build to a version.
    /// </summary>
    [Description("Build link")]
    BuildLink = 9,

    /// <summary>
    /// Export compliance answer of a build.
    /// </summary>
    [Description("Export compliance")]
    ExportCompliance = 10,

    /// <summary>
    /// Release type and phased release of a version.
    /// </summary>
    [Description("Release settings")]
    ReleaseSettings = 11,

    /// <summary>
    /// A release on a Play track.
    /// </summary>
    [Description("Track release")]
    TrackRelease = 12,

    /// <summary>
    /// Staged or phased rollout change.
    /// </summary>
    [Description("Rollout")]
    Rollout = 13,

    /// <summary>
    /// Tester groups of a Play track.
    /// </summary>
    [Description("Testers")]
    Testers = 14,

    /// <summary>
    /// Android App Bundle upload.
    /// </summary>
    [Description("Bundle upload")]
    BundleUpload = 15,

    /// <summary>
    /// Play Data safety form.
    /// </summary>
    [Description("Data safety")]
    DataSafety = 16,

    /// <summary>
    /// Submitting a version for App Review.
    /// </summary>
    [Description("Submit for review")]
    SubmitForReview = 17,

    /// <summary>
    /// Creating a new App Store version (POST /v1/appStoreVersions) when no editable one is left on the platform.
    /// </summary>
    [Description("New App Store version")]
    AppStoreVersionCreate = 18,

    /// <summary>
    /// A Microsoft Store change (listings, images, packages, pricing, installers, rollout, flights, add-ons, discarding a
    /// draft); what it writes is in the plan's Microsoft change set.
    /// </summary>
    [Description("Microsoft Store change")]
    MsChange = 50,

    /// <summary>
    /// A winget manifest pull request (new version or locale texts); applying it opens the pull request.
    /// </summary>
    [Description("winget pull request")]
    WingetChange = 100,

    /// <summary>
    /// A Chrome Web Store change (upload a package and submit it, raise the deploy percentage, cancel a submission, roll
    /// back); what it writes is in the plan's Chrome change.
    /// </summary>
    [Description("Chrome Web Store change")]
    ChromeChange = 110,

    /// <summary>
    /// A Firefox Add-ons change (listing texts and links, categories, previews, icon, a new version upload with its release
    /// notes and source code); what it writes is in the plan's Firefox change.
    /// </summary>
    [Description("Firefox Add-ons change")]
    FirefoxChange = 120,

    /// <summary>
    /// Subscriptions, offers, In-App Purchases and Play products (phase 7).
    /// </summary>
    [Description("Monetization")]
    Monetization = 70,

    /// <summary>
    /// App Store Server Notifications addresses.
    /// </summary>
    [Description("Server notifications")]
    ServerNotifications = 71,

    /// <summary>
    /// Sandbox tester settings.
    /// </summary>
    [Description("Sandbox testers")]
    SandboxTesters = 72,

    /// <summary>
    /// A store listing experiment or custom product page (App Store); what it writes is in the plan's experiment change
    /// set.
    /// </summary>
    [Description("Store listing experiment")]
    AsoExperiment = 80,
}
