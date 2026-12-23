# EAS builds

storeasy can start Expo EAS builds of your apps through the Expo API, follow them, and hand the finished package to
the [build intake](ci-intake.md) or submit it with EAS Submit. A build starts only when a member asks for it (in the
web app or over MCP) and types the confirmation; nothing starts on a schedule.

An instance admin can switch the whole feature off with the `EasBuilds` feature flag (the EAS tab and the Expo section
of the connections page disappear, the endpoints and MCP tools answer 503 and the schedules stop).

## Connect Expo

On **Connections**, the **Expo (EAS builds)** section takes one Expo access token per organization (Manage connections
permission). Use a robot token: [connecting-stores.md](connecting-stores.md#expo-eas-builds). storeasy asks Expo whose
token it is (`meActor`) and refuses a token Expo does not accept. The token is sealed with the same envelope encryption
as store credentials and never shown again; the section shows only the robot or user it belongs to. The token is never
handled by MCP.

## Link an app

The **EAS** tab of an app lists the EAS projects the token can see. The project whose latest build has the bundle id or
package name of the app's store records comes first, then a project whose slug or name matches the app's name. Linking
stores the project id, account and slug (Edit content permission) and reads the project's recent builds.

## Start a build

EAS builds from the GitHub repository connected to the project on expo.dev (**Project settings > GitHub**), so nothing
is uploaded from storeasy. Without that connection storeasy cannot start builds and the tab links to the project's
GitHub settings on expo.dev.

**Start build** (Release to test tracks permission) asks for:

- the platform: iOS, Android or both (one build each);
- the build profile: read from `eas.json` at the root of the repository when the organization has a GitHub token
  (Package registries credentials) that can read it, otherwise `development`, `preview` and `production` are offered and
  any name can be typed;
- the git ref: a branch, tag or commit;
- what happens after the build (see below);
- the confirmation: the app name and the platform word, for example `Pusula iOS`, `Pusula Android` or `Pusula all`.

The dialog shows the builds included in the Expo plan and, for iOS, the check of capabilities and signing files (both
below). storeasy calls `githubApp.createGitHubBuild`; Expo answers
with a background job receipt, and the build appears in the list as **Requested** until Expo created it.

## Included builds and paid builds

The EAS tab and the start dialog show how much of the builds included in the plan is used in this billing period, for
the Expo account that owns the linked project: used, limit, percent and the date they are renewed. The numbers are
Expo's own (`Account.usageMetrics.byBillingPeriod` and `Account.billingPeriodUsage`), in one of two units:

- **builds**: a number of builds against a limit, on some plans also per platform;
- **credit**: US dollars against the plan's build credit. A build costs more or less of it by platform and machine.

A build that would be charged is **not started**, in the web app and over MCP. That is the case when the included
builds are used up, when Expo already charges for builds of this period, or when the builds asked for do not fit any
more (both platforms are two builds). Builds storeasy knows to be running are added, because Expo counts them late;
close to the limit this can refuse a build that would still have been included. The usage is read again at every start,
and starts of one Expo account run one after the other. From 80 percent on storeasy warns.

Whoever manages connections can allow paid builds with **Block paid builds** in the Expo section of the connections
page. It is on by default and there is no way around it when starting a build.

If the usage cannot be read (the token's role may not see it, Expo is down) or Expo names no limit, storeasy shows
**Unknown** and does not guess: Expo sends the same answer for an unlimited plan and for one where every build is
charged. While paid builds are blocked, such a start needs a second acknowledgement besides the typed confirmation. The
same holds near the end of a credit for a platform without a build in this period, whose cost is not known.

The free plan is never charged; Expo refuses its builds at the limit, and storeasy refuses them earlier with the reason.

## iOS check before a build

A capability the app uses but its App ID does not have (HealthKit in the app config, for example) makes the build fail
after it took a place in the queue. Before an iOS build storeasy compares, read only:

| Source | What is read |
|---|---|
| GitHub (the organization's GitHub token) | `eas.json`: store or internal distribution, simulator, `credentialsSource`; `app.config.json` or `app.json`: bundle id, `ios.entitlements`, `ios.associatedDomains`, config plugins and `extra.eas.build.experimental.ios.appExtensions` |
| App Store Connect (the connection of the app's App Store record) | The App ID, its capabilities, its provisioning profiles, and the entitlement names inside the profile EAS uses |
| Expo | State and dates of the provisioning profile and distribution certificate stored for the project |

Config plugins known to add an entitlement: `expo-notifications` (push), `expo-apple-authentication`,
`react-native-health` and `@kingstinct/react-native-healthkit` (HealthKit), `react-native-nfc-manager`,
`@stripe/stripe-react-native` with a merchant identifier (Apple Pay), `expo-share-intent` (App Groups). Entitlements
added by other plugins are not seen.

A dynamic config (`app.config.ts`, `app.config.js`) is **never executed**, and a committed `ios` project is not read:
storeasy then says that the needed capabilities could not be determined, and still checks the signing files.

Certain problems stop the start: a capability missing on the App ID, an entitlement missing in the profile, no signing
files, an expired or invalid profile, an expired certificate. Each comes with the steps and a link to fix it. **Start
anyway** (`IgnorePreflightErrors`) overrides them; the override and what it ignored are audited. Everything storeasy
cannot tell for sure is a warning: a source that did not answer, an unknown build profile, credentials kept in the
repository, a profile or certificate that expires within 30 days, and signing files EAS can renew itself because the
project has an App Store Connect API key on expo.dev.

storeasy changes nothing at Apple or Expo here. The profile is read in memory for its entitlement names; its content,
certificates and keys are not requested from Expo and never stored or logged. The App Store Connect API key needs
access to certificates, identifiers and profiles; without it the capabilities are reported as not checked.

## Follow builds

Every two minutes storeasy reads the builds still running (and the receipts of requested builds) from Expo: state
(requested, new, in queue, in progress, canceling, finished, errored, canceled, not started), platform, profile, app
version and build number, commit, the build's page on expo.dev, logs, the package address, dates and the error. A
build that finished, failed or was canceled is audited and notified. Builds started elsewhere (eas-cli, GitHub
triggers) are read when the app is linked, with **Read builds**, and every hour, and shown as started outside storeasy.

A queued or running build can be canceled (`build.cancelBuild`, Release to test tracks).

## After the build

When starting a build, choose what happens once it finished; each app keeps defaults under **Defaults of this app**:

| Choice | What storeasy does |
|---|---|
| Nothing | Nothing; the package can still be sent or submitted by hand. |
| Send to intake | Downloads the package (IPA, AAB, APK; only from `expo.dev`, `*.expo.dev` and `storage.googleapis.com`) into the build intake; the app's delivery rule takes it to TestFlight or a Play test track as for any upload. |
| EAS Submit | Submits the build with EAS Submit: iOS to App Store Connect (TestFlight), Android to the chosen Play track and release status. |

**Prepare the review or production plan** (optional): once the build reached its test channel (on the App Store a
processed build with its build number, on Play the delivered intake package or the finished submission), storeasy
prepares the plans and leaves them pending: on the App Store attaching the build to the editable version (with the
export compliance answer of an earlier build of the app when the build has none) and the review submission; on Play the
production release of its version code. Owners and admins are notified with a link to the plan. **Nothing is approved
automatically**: the plans keep their own permission (Submit for review, Release to production) and typed confirmation.
On the App Store, approve the build plan before the review submission. If the build does not reach its test channel
within 24 hours, the step stops with a note on the build.

## Hand off by hand

On a finished build:

- **Send to intake** hands the package to the build intake (Release to test tracks).
- **EAS Submit** submits it (Release to test tracks; the Play production track also needs Release to production) after
  the typed confirmation. EAS Submit uses the credentials stored on expo.dev: for iOS the App Store Connect API key
  for submissions of the project (`eas credentials`) and the Apple app id of the app's App Store record in storeasy;
  for Android the Google service account key for submissions and the package name of the app's Google Play record.
  storeasy never sends its own store keys to Expo. Without those credentials the dialog links to the project's
  credentials on expo.dev.

Submissions are followed like builds (waiting for the build, in queue, in progress, finished, errored, canceled),
audited and notified, and listed under **EAS Submit**.

## Permissions

| Action | Permission |
|---|---|
| See the EAS tab, builds, submissions and profiles | Any member |
| Link or unlink a project, save the defaults, read builds | Edit content |
| Start or cancel a build, send to intake, EAS Submit | Release to test tracks (Play production track: Release to production) |
| See the included builds and the iOS check | Any member |
| Add or remove the Expo token, block or allow paid builds | Manage connections |

## MCP

`eas_projects_list`, `eas_builds_list`, `eas_build_get`, `eas_build_profiles`, `eas_usage_get`, `eas_preflight_get`,
`eas_submissions_list` and `eas_submission_get` read; `eas_project_link`, `eas_chain_save` and `eas_builds_sync` write storeasy data;
`eas_build_start` and `eas_submit_start` need `confirm: true` and the typed `confirmText`, and return the storeasy ids
to follow with `eas_build_get` and `eas_submission_get`; `eas_build_cancel` and `eas_build_send_to_intake` act on a
build. `eas_build_start` returns `builds` and `usage`; it follows the same two checks, with `acknowledgeUnknownUsage` and
`ignorePreflightErrors` as the acknowledgements. Paid builds can only be allowed in the web app. Permissions and audit are the same as in the web app ([mcp.md](mcp.md)).
