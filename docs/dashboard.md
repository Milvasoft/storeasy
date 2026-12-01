# Dashboard and revenue

The **Dashboard** is the first item in the menu and the screen storeasy opens after sign in. It shows every app of the
organization over one period: revenue, downloads, store page conversion, ratings, release state and what needs
attention. Everything on it is read from storeasy's own daily rows; opening it never calls a store.

## Period

Pick 7, 30 or 90 days, or any custom period up to 366 days. A period ends yesterday at the latest (stores publish a day
or two late) and is compared with the period of the same length right before it. The change badges show that
comparison; a dash means there was nothing to compare with.

## Figures and their sources

Every tile says where its number comes from.

| Figure | Source |
|---|---|
| Revenue (proceeds) | The App Store and Google Play sales reports: what the store pays out after its commission, converted to the reporting currency |
| Units sold | The same sales reports (paid downloads, in-app purchases and subscription purchases; refunds count negative) |
| Downloads, page views, conversion | [Store page performance](connecting-stores.md#store-page-performance) |
| Average rating, new reviews | The reviews storeasy reads from the stores |
| Active subscriptions, MRR, trials | RevenueCat, when connected |

**RevenueCat is shown apart and never added to the store revenue.** The store reports and RevenueCat describe the same
purchases, so adding them would count the money twice. The revenue tile, the chart and the apps table always use the
store reports; RevenueCat's figures sit in their own card, labelled "Source: RevenueCat".

Google Play proceeds are estimates until Google publishes the month's earnings report (early the next month): storeasy
takes the price from the estimated sales report and subtracts the service fee (`Storeasy:Revenue:PlayEstimatedServiceFee`,
15 percent by default). When the earnings report arrives its actual amounts replace the estimates of that month. The
dashboard says when a period still holds estimates.

## Reporting currency

Amounts are converted to the organization's reporting currency (USD by default; an organization manager can pick EUR,
TRY, GBP or one of about twenty major currencies the European Central Bank publishes) with the ECB's daily reference
rates: the rate of the sale's day, or the latest one of the 10 days before it (weekends and holidays have none). A currency without an ECB rate is left out of the totals and named
under the tiles.

## Chart, apps and attention

- **Daily:** revenue or downloads per day, for all apps together or for one app picked from the list.
- **Apps:** each app's revenue and downloads with their change, average rating, new reviews, the latest version state per
  store, open rejections and the last release date. The app name opens its store performance tab.
- **Needs attention:** refused or expiring store keys (30 days ahead), open rejections, change plans waiting for
  approval, compliance deadlines of the next 30 days, jobs and EAS builds that failed in the last 7 days and open
  package alerts. Each item links to the page that fixes it.

## Revenue sources

The **Revenue sources** card at the bottom of the dashboard holds the settings:

- **Reporting currency** (Manage organization permission).
- **App Store:** the vendor number of each App Store Connect connection (Manage connections permission). The key needs
  the Sales, Finance or Admin role; see [connecting-stores.md](connecting-stores.md#revenue).
- **Google Play:** the reports bucket already set for store performance; nothing new to enter.
- **Microsoft Store:** Partner Center has no official revenue API, so Microsoft Store revenue is not shown.
- **RevenueCat:** an optional secret API key (v2) (Manage connections permission), then each app is linked to its
  RevenueCat project on the app's store performance tab (Edit content permission).

storeasy reads the sales reports and RevenueCat every morning at 05:30 UTC and when someone with the Editor role or
above presses **Fetch now**. The first App Store read goes back 90 days and the first Play read 3 months; later App
Store reads repeat the last 7 days. Each read is a job with its steps in Live activity; a refused key shows on the
source with what to change.

## An app's revenue

The app's **Store performance** tab has a **Revenue** section for the tab's period and store: proceeds, customer spend
and units with the change, daily proceeds, revenue by country and by product type (paid app, in-app purchase,
subscription), and the app's RevenueCat figures with its project link.

## MCP

`dashboard_get` and `revenue_get` read the same figures; `revenue_sources_get`, `revenuecat_projects_list`,
`revenuecat_project_link` and `revenue_sync` cover the sources ([mcp.md](mcp.md)). The RevenueCat key is never handled
by MCP; it is entered on the web only.
