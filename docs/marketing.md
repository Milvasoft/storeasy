# Marketing

The **Marketing** screen shows how people find every project, side by side over one period: site visits, Google
searches, app downloads, package downloads and revenue. Everything on it is read from storeasy's own daily rows; opening
it asks neither OpenPanel nor a store.

## Projects

It is not only for mobile apps. Everything the organization has gets a row by itself:

- a site read from OpenPanel (a web product, a landing page, a blog, documentation),
- an app with its sites,
- a [package group](package-registries.md), or a followed package that is in no group.

**Combine** (Edit content permission) puts what belongs together into one project with a name of its own, for example a
web product with its documentation site and its command line package. The numbers are added up on the project's row and
shown one by one in its details. Each app, site, group and package belongs to one project at most. Taking a project apart
deletes only the grouping: its parts get their own rows back.

Hidden apps have no row, but the totals include them. The chips above the table show only sites, apps or packages.

## Figures and their sources

| Figure | Source |
|---|---|
| Site visits | Sessions counted by [OpenPanel](https://openpanel.dev) |
| Google clicks, impressions, average position | Google Search Console, through the same OpenPanel project |
| App downloads, store page views | [Store page performance](connecting-stores.md#store-page-performance), plus the downloads of your [own store](own-store.md) |
| Package downloads | The public counters of the [package registries](package-registries.md) (npm, NuGet, PyPI...) |
| Revenue (proceeds) | The [store sales reports](dashboard.md#figures-and-their-sources), in the reporting currency |

- A dash means the figure has no source yet. It is never shown as zero.
- Package downloads are never added to app downloads: registries also count build servers and mirrors. A package followed
  for less than the previous period has no comparison.
- A period (7, 30 or 90 days, or any up to 366 days) ends yesterday at the latest and is compared with the period of the
  same length right before it.
- Google delivers search data two or three days late. The search figures end on the latest day Google has given and are
  compared with the same number of days of the previous period, so the missing days do not look like a drop.
- The average position is weighted by impressions. Lower is better, so it has no change badge.

## Details of a project

The project's name opens its details: the figures by day and, for each site, pages per visit, bounce rate, visit length,
visit sources, the searches people came with and the pages Google showed. The lists hold ten rows each and cover the 28
days before the last read, whatever period is picked.

## Connecting OpenPanel

storeasy does no tracking of its own. It reads a running OpenPanel, on your own server or on OpenPanel Cloud:

1. In OpenPanel create a project for each site and add its script to the site.
2. For Google searches connect Search Console to each project in OpenPanel. On your own server this needs a Google OAuth
   client with the Search Console API enabled; OpenPanel's self hosting guide lists the settings. Keep the Google app out
   of the "Testing" state: Google ends its access every 7 days there.
3. In the organization settings of OpenPanel create a client of type **root**, so that one client reads every project.
4. In storeasy open **Marketing > Connect OpenPanel** (Manage connections permission) and enter the API address, the
   client id and the client secret. The API address is `https://api.openpanel.dev` for OpenPanel Cloud; on your own server
   it is usually the panel's address followed by `/api`. It has to be a public address; use https.
5. Leave **Add every project by itself** on, and each OpenPanel project becomes a site, now and whenever a new one appears
   there. A project with the same name as an app is linked to that app. A site you remove is not added again unless you
   add it by hand.
6. With the switch off, use **Add site** (Edit content permission): pick the OpenPanel project, and the app the site
   belongs to if it has one. An OpenPanel project belongs to one site.

The connection is checked with a read before it is saved. The secret is stored encrypted and never returned; to change
only the secret, leave the rest as it is. Removing the connection stops the reads and keeps the sites and their numbers.
Removing a site, or picking another OpenPanel project for it, deletes the daily rows storeasy keeps for it. storeasy only
reads: nothing changes in OpenPanel.

## When it is read

Every morning at 05:45 UTC, when a site gets an OpenPanel project, and when someone with the Editor role or above presses
**Fetch now**. The first read of a site goes back 180 days (`Storeasy:Marketing:BackfillDays`); later reads repeat the last
week. A site that could not be read shows the reason on its own row in **Site data**, and the others go on. OpenPanel limits how many
requests it answers in ten seconds; when it says it is busy, storeasy waits and asks once more.

The same numbers are available over [MCP](mcp.md) with `marketing_get` and `marketing_project_get`;
`marketing_projects_list`, `marketing_project_save` and `marketing_project_remove` put projects together and apart.
