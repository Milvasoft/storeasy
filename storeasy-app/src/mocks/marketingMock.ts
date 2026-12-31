import { http, HttpResponse, type HttpHandler } from 'msw'

// The dev mock's marketing endpoints (MarketingController): an OpenPanel connection, the demo apps with their sites, a blog,
// a web product with its docs and command line package put together as one project, and a package group, with sample
// numbers. Sites and projects can be added, changed and removed until the page is reloaded.

const BASE = '*/api/v1.0'

function envelope<T>(data: T) {
  return HttpResponse.json({ isSuccess: true, statusCode: 200, messages: [], data })
}

function refuse(key: string, message: string, status: number) {
  return HttpResponse.json({ isSuccess: false, statusCode: status, messages: [{ key, message, type: 3 }], data: null }, { status })
}

function day(offset: number): string {
  const date = new Date()
  date.setUTCDate(date.getUTCDate() - offset)
  return date.toISOString().slice(0, 10)
}

const NONE = { Value: null, Previous: null, Change: null }

function figure(value: number, previous: number) {
  return { Value: value, Previous: previous, Change: previous ? (value - previous) / previous : null }
}

interface MockSite {
  Id: number
  AppId: number | null
  Name: string
  Url: string | null
  ProjectId: string
  ProjectName: string
  DashboardUrl: string
  SearchLatestDate: string | null
  SyncedDate: string | null
  SyncError: string | null
}

const OPENPANEL_PROJECTS = [
  { Id: 'pusula-site', Name: 'Pusula site', Url: 'https://pusula.example' },
  { Id: 'mola-site', Name: 'Mola site', Url: 'https://mola.example' },
  { Id: 'studio-blog', Name: 'Studio blog', Url: 'https://blog.example' },
  { Id: 'rota-web', Name: 'Rota web', Url: 'https://rota.example' },
  { Id: 'rota-docs', Name: 'Rota docs', Url: 'https://docs.rota.example' },
  { Id: 'mola-docs', Name: 'Mola docs', Url: 'https://docs.mola.example' },
]

function mockSite(id: number, appId: number | null, projectIndex: number, search: boolean): MockSite {
  const project = OPENPANEL_PROJECTS[projectIndex]
  return {
    Id: id,
    AppId: appId,
    Name: project.Name,
    Url: project.Url,
    ProjectId: project.Id,
    ProjectName: project.Name,
    DashboardUrl: `https://openpanel.example/studio/${project.Id}`,
    SearchLatestDate: search ? day(3) : null,
    SyncedDate: `${day(0)}T05:45:00Z`,
    SyncError: null,
  }
}

let sites: MockSite[] = [
  mockSite(1, 101, 0, true),
  mockSite(2, 103, 1, false),
  mockSite(3, null, 2, true),
  mockSite(4, null, 3, true),
  mockSite(5, null, 4, true),
]
let nextId = 6
let connection: Record<string, unknown> | null = {
  BaseUrl: 'https://openpanel.example/api',
  ClientId: 'storeasy-demo',
  FollowProjects: true,
  Status: 2,
  LastVerifiedDate: `${day(0)}T05:45:00Z`,
  LastVerifyError: null,
}

const APPS = [
  { AppId: 101, Name: 'Pusula', revenue: 72, downloads: 55 },
  { AppId: 103, Name: 'Mola', revenue: 10, downloads: 12 },
]

// Registry 1 is npm, 2 NuGet.
const GROUPS = [{ Id: 1, Name: 'Pusula SDK' }]
const PACKAGES = [
  { Id: 1, Name: '@kuzeylab/pusula-sdk', Registry: 1, GroupId: 1, downloads: 240, total: 48210 },
  { Id: 2, Name: 'KuzeyLab.Pusula.Client', Registry: 2, GroupId: 1, downloads: 85, total: 12940 },
  { Id: 3, Name: 'rota-cli', Registry: 1, GroupId: null, downloads: 130, total: 20480 },
]
type MockPackage = (typeof PACKAGES)[number]

// Part kinds: 1 app, 2 site, 3 package group, 4 package.
interface MockProject {
  Id: number
  Name: string
  Parts: Array<{ Kind: number; Id: number }>
}
let combined: MockProject[] = [
  {
    Id: 1,
    Name: 'Rota',
    Parts: [
      { Kind: 2, Id: 4 },
      { Kind: 2, Id: 5 },
      { Kind: 4, Id: 3 },
    ],
  },
]
let nextProjectId = 2

const projectOf = (kind: number, id: number) =>
  combined.find((project) => project.Parts.some((part) => part.Kind === kind && part.Id === id))?.Id ?? null

/** A number that moves from day to day but stays the same between two reads. */
function wave(seed: number, base: number, index: number): number {
  return Math.round(base * (0.8 + (((index + 3) * (seed + 5)) % 9) / 20))
}

const visitsOf = (site: MockSite, index: number) => (site.SyncedDate ? wave(site.Id, 90 / site.Id + 30, index) : null)
const clicksOf = (site: MockSite, index: number, days: number) =>
  site.SearchLatestDate && index < days - 2 ? wave(site.Id + 2, 24 / site.Id + 6, index) : null

function sumOf(values: Array<number | null>): number | null {
  const known = values.filter((value): value is number => value != null)
  return known.length > 0 ? known.reduce((sum, value) => sum + value, 0) : null
}

function period(url: URL) {
  const from = url.searchParams.get('From')
  const to = url.searchParams.get('To')
  const days =
    from && to
      ? Math.round((Date.parse(`${to}T00:00:00Z`) - Date.parse(`${from}T00:00:00Z`)) / 86_400_000) + 1
      : Number(url.searchParams.get('Days') ?? 30)
  const last = from && to ? Math.round((Date.parse(`${day(0)}T00:00:00Z`) - Date.parse(`${to}T00:00:00Z`)) / 86_400_000) : 1
  return { days, last, dates: Array.from({ length: days }, (_, index) => day(last + days - 1 - index)) }
}

function dailyOf(dates: string[], ownSites: MockSite[], apps: typeof APPS, packages: MockPackage[]) {
  return dates.map((date, index) => ({
    Date: date,
    Visits: sumOf(ownSites.map((site) => visitsOf(site, index))),
    SearchClicks: sumOf(ownSites.map((site) => clicksOf(site, index, dates.length))),
    Downloads: sumOf(apps.map((app) => wave(app.AppId, app.downloads, index))),
    PackageDownloads: sumOf(packages.map((item) => wave(item.Id + 4, item.downloads, index))),
    Revenue: sumOf(apps.map((app) => wave(app.AppId + 1, app.revenue, index))),
  }))
}

function figuresOf(daily: ReturnType<typeof dailyOf>, apps: typeof APPS) {
  const total = (metric: 'Visits' | 'SearchClicks' | 'Downloads' | 'PackageDownloads' | 'Revenue', growth: number) => {
    const value = sumOf(daily.map((item) => item[metric]))
    return value == null ? NONE : figure(value, Math.round(value / growth))
  }
  const clicks = total('SearchClicks', 1.31)
  return {
    Visits: total('Visits', 1.18),
    SearchClicks: clicks,
    SearchImpressions: clicks.Value == null ? NONE : figure(clicks.Value * 34, clicks.Value * 29),
    SearchPosition: clicks.Value == null ? NONE : { Value: 11.4, Previous: 13.2, Change: null },
    StorePageViews: apps.length > 0 ? figure(apps.length * 5900, apps.length * 5500) : NONE,
    Downloads: total('Downloads', 0.94),
    PackageDownloads: total('PackageDownloads', 1.12),
    Revenue: total('Revenue', 1.08),
  }
}

const packageDto = ({ Id, Name, Registry }: MockPackage) => ({ Id, Name, Registry })

/** The rows as the API builds them: the projects put together first, then what belongs to none. */
function projectsOf(dates: string[]) {
  const appProject = (appId: number | null) => (appId == null ? null : projectOf(1, appId))
  const siteProject = (site: MockSite) => projectOf(2, site.Id) ?? appProject(site.AppId)
  const packageProject = (item: MockPackage) => projectOf(4, item.Id) ?? (item.GroupId == null ? null : projectOf(3, item.GroupId))
  const row = (key: Record<string, number>, name: string, apps: typeof APPS, own: MockSite[], packages: MockPackage[]) => ({
    ProjectId: key.ProjectId ?? null,
    AppId: key.AppId ?? null,
    SiteId: key.SiteId ?? null,
    PackageGroupId: key.PackageGroupId ?? null,
    PackageId: key.PackageId ?? null,
    Name: name,
    IconUrl: null,
    Apps: apps.map((app) => ({ Id: app.AppId, Name: app.Name, IconUrl: null })),
    Sites: own,
    Packages: packages.map(packageDto),
    Figures: figuresOf(dailyOf(dates, own, apps, packages), apps),
  })
  const freeSites = sites.filter((site) => siteProject(site) == null)
  const freePackages = PACKAGES.filter((item) => packageProject(item) == null)
  return [
    ...combined.map(({ Id: id, Name: name }) =>
      row(
        { ProjectId: id },
        name,
        APPS.filter((app) => appProject(app.AppId) === id),
        sites.filter((site) => siteProject(site) === id),
        PACKAGES.filter((item) => packageProject(item) === id),
      ),
    ),
    ...APPS.filter((app) => appProject(app.AppId) == null).map((app) =>
      row(
        { AppId: app.AppId },
        app.Name,
        [app],
        freeSites.filter((site) => site.AppId === app.AppId),
        [],
      ),
    ),
    ...freeSites.filter((site) => site.AppId == null).map((site) => row({ SiteId: site.Id }, site.Name, [], [site], [])),
    ...GROUPS.filter((group) => projectOf(3, group.Id) == null).map((group) =>
      row(
        { PackageGroupId: group.Id },
        group.Name,
        [],
        [],
        freePackages.filter((item) => item.GroupId === group.Id),
      ),
    ),
    ...freePackages.filter((item) => item.GroupId == null).map((item) => row({ PackageId: item.Id }, item.Name, [], [], [item])),
  ]
}

const HIGHLIGHTS = {
  From: day(28),
  To: day(1),
  Referrers: [
    { Name: 'google.com', Count: 1240, Impressions: null, Position: null },
    { Name: null, Count: 610, Impressions: null, Position: null },
    { Name: 'apps.apple.com', Count: 188, Impressions: null, Position: null },
  ],
  Queries: [
    { Name: 'offline map app', Count: 214, Impressions: 6120, Position: 6.3 },
    { Name: 'pusula', Count: 190, Impressions: 410, Position: 1.2 },
    { Name: 'hiking route planner', Count: 61, Impressions: 3900, Position: 14.8 },
  ],
  Pages: [
    { Name: 'https://pusula.example/', Count: 322, Impressions: 5210, Position: 5.1 },
    { Name: 'https://pusula.example/guides/offline-maps', Count: 143, Impressions: 5220, Position: 9.4 },
  ],
}

export const marketingMockHandlers: HttpHandler[] = [
  http.get(`${BASE}/marketing/overview`, ({ request }) => {
    const { days, last, dates } = period(new URL(request.url))
    const daily = dailyOf(dates, sites, APPS, PACKAGES)
    return envelope({
      From: dates[0],
      To: dates[days - 1],
      PreviousFrom: day(last + days * 2 - 1),
      PreviousTo: day(last + days),
      Currency: 'USD',
      HasConnection: connection != null,
      HasRevenueSource: true,
      SearchThrough: sites.some((site) => site.SearchLatestDate) ? day(3) : null,
      Totals: figuresOf(daily, APPS),
      Daily: daily,
      Projects: projectsOf(dates),
    })
  }),
  http.get(`${BASE}/marketing/project`, ({ request }) => {
    const url = new URL(request.url)
    const { days, dates } = period(url)
    const project = projectsOf(dates).find((item) =>
      (['ProjectId', 'AppId', 'SiteId', 'PackageGroupId', 'PackageId'] as const).some(
        (key) => item[key] != null && String(item[key]) === url.searchParams.get(key),
      ),
    )
    if (!project) {
      return refuse('MarketingSiteNotFound', 'Site not found.', 404)
    }
    const apps = APPS.filter((app) => project.Apps.some((item) => item.Id === app.AppId))
    const packages = PACKAGES.filter((item) => project.Packages.some((own) => own.Id === item.Id))
    return envelope({
      From: dates[0],
      To: dates[days - 1],
      Currency: 'USD',
      SearchThrough: project.Sites.some((site) => site.SearchLatestDate) ? day(3) : null,
      Project: project,
      Daily: dailyOf(dates, project.Sites, apps, packages),
      Sites: project.Sites.map((site) => ({
        Site: site,
        Figures: figuresOf(dailyOf(dates, [site], [], []), []),
        Engagement: site.SyncedDate ? { PagesPerVisit: 2.4, BounceRate: 0.46, VisitSeconds: 83 } : null,
        Highlights: !site.SyncedDate ? null : site.SearchLatestDate ? HIGHLIGHTS : { ...HIGHLIGHTS, Queries: [], Pages: [] },
      })),
      Packages: packages.map((item) => ({
        Package: packageDto(item),
        Downloads: figuresOf(dailyOf(dates, [], [], [item]), []).PackageDownloads,
        TotalDownloads: item.total,
      })),
    })
  }),
  http.get(`${BASE}/marketing/projects`, () =>
    envelope({
      Projects: combined.map(({ Id, Name }) => ({ Id, Name })),
      Parts: [
        ...APPS.map((app) => ({ Kind: 1, Id: app.AppId, Name: app.Name, Url: null, Registry: null })),
        ...sites
          .filter((site) => site.AppId == null)
          .map((site) => ({ Kind: 2, Id: site.Id, Name: site.Name, Url: site.Url, Registry: null })),
        ...GROUPS.map((group) => ({ Kind: 3, Id: group.Id, Name: group.Name, Url: null, Registry: null })),
        ...PACKAGES.filter((item) => item.GroupId == null).map((item) => ({ Kind: 4, ...packageDto(item), Url: null })),
      ].map((part) => ({ ...part, ProjectId: projectOf(part.Kind, part.Id) })),
    }),
  ),
  http.put(`${BASE}/marketing/project`, async ({ request }) => {
    const body = (await request.json()) as { ProjectId?: number; Name: string; Parts: MockProject['Parts'] }
    if (combined.some((project) => project.Id !== body.ProjectId && project.Name.toLowerCase() === body.Name.toLowerCase())) {
      return refuse('MarketingProjectExists', 'A project with this name already exists.', 409)
    }
    const saved = { Id: body.ProjectId ?? nextProjectId++, Name: body.Name, Parts: body.Parts }
    const taken = (part: MockProject['Parts'][number]) => body.Parts.some((own) => own.Kind === part.Kind && own.Id === part.Id)
    combined = [
      ...combined
        .filter((project) => project.Id !== saved.Id)
        .map((project) => ({ ...project, Parts: project.Parts.filter((part) => !taken(part)) })),
      saved,
    ]
    return envelope({ Id: saved.Id, Name: saved.Name })
  }),
  http.delete(`${BASE}/marketing/project`, async ({ request }) => {
    const body = (await request.json()) as { ProjectId: number }
    combined = combined.filter((project) => project.Id !== body.ProjectId)
    return envelope(body.ProjectId)
  }),
  http.get(`${BASE}/marketing/sources`, () => envelope({ Connection: connection, Sites: sites })),
  http.post(`${BASE}/marketing/sync`, () => refuse('FeatureDisabled', 'Not available in the demo.', 503)),
  http.put(`${BASE}/marketing/openpanel/connection`, async ({ request }) => {
    const body = (await request.json()) as { BaseUrl: string; ClientId: string; FollowProjects: boolean }
    connection = {
      BaseUrl: body.BaseUrl,
      ClientId: body.ClientId,
      FollowProjects: body.FollowProjects,
      Status: 2,
      LastVerifiedDate: new Date().toISOString(),
      LastVerifyError: null,
    }
    return envelope(connection)
  }),
  http.delete(`${BASE}/marketing/openpanel/connection`, () => {
    connection = null
    return envelope(1)
  }),
  http.get(`${BASE}/marketing/openpanel/projects`, () =>
    envelope(
      OPENPANEL_PROJECTS.map((project) => ({ ...project, SiteId: sites.find((site) => site.ProjectId === project.Id)?.Id ?? null })),
    ),
  ),
  http.put(`${BASE}/marketing/site`, async ({ request }) => {
    const body = (await request.json()) as { SiteId?: number; AppId?: number; Name: string; Url?: string; ProjectId: string }
    const index = OPENPANEL_PROJECTS.findIndex((project) => project.Id === body.ProjectId)
    if (index < 0) {
      return refuse('OpenPanelProjectNotFound', 'OpenPanel project not found.', 404)
    }
    const existing = sites.find((site) => site.Id === body.SiteId)
    const site: MockSite = {
      ...(existing?.ProjectId === body.ProjectId ? existing : mockSite(existing?.Id ?? nextId++, null, index, false)),
      AppId: body.AppId ?? null,
      Name: body.Name,
      Url: body.Url ?? null,
    }
    sites = existing ? sites.map((item) => (item === existing ? site : item)) : [...sites, site]
    return envelope(site)
  }),
  http.delete(`${BASE}/marketing/site`, async ({ request }) => {
    const body = (await request.json()) as { SiteId: number }
    sites = sites.filter((site) => site.Id !== body.SiteId)
    return envelope(body.SiteId)
  }),
]
