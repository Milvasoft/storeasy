import type { HttpHandler } from 'msw'
import { beforeEach } from 'vitest'
import { ConnectionStatus } from '@/lib/api/types'
import { MarketingPartKind } from '@/features/marketing/types'
import type {
  MarketingFiguresDto,
  MarketingOverviewDto,
  MarketingProjectDetailDto,
  MarketingProjectDto,
  MarketingProjectInput,
  MarketingProjectsDto,
  MarketingSiteDto,
  MarketingSourcesDto,
  OpenPanelConnectionDto,
  OpenPanelProjectDto,
} from '@/features/marketing/types'
import { figure } from './dashboard'
import { endpoint, envelope, errorResponse } from './handlers'
import { server } from './server'

// The marketing fake backend (MarketingController): DTO builders typed with the screen's own contract, the data the
// handlers answer with, and one handler per endpoint of src/features/marketing/api.ts (marketingContract.test.ts checks
// the pairing).

export function marketingFigures(overrides: Partial<MarketingFiguresDto> = {}): MarketingFiguresDto {
  return {
    Visits: figure(null),
    SearchClicks: figure(null),
    SearchImpressions: figure(null),
    SearchPosition: figure(null),
    StorePageViews: figure(null),
    Downloads: figure(null),
    PackageDownloads: figure(null),
    Revenue: figure(null),
    ...overrides,
  }
}

export function openPanelConnection(overrides: Partial<OpenPanelConnectionDto> = {}): OpenPanelConnectionDto {
  return {
    BaseUrl: 'https://stats.example.com/api',
    ClientId: 'storeasy-client',
    FollowProjects: false,
    Status: ConnectionStatus.Verified,
    LastVerifiedDate: '2026-12-01T05:45:00Z',
    LastVerifyError: null,
    ...overrides,
  }
}

export function marketingSite(overrides: Partial<MarketingSiteDto> = {}): MarketingSiteDto {
  return {
    Id: 11,
    AppId: 101,
    Name: 'Pusula site',
    Url: 'https://pusula.example',
    ProjectId: 'pusula-site',
    ProjectName: 'Pusula web',
    DashboardUrl: 'https://stats.example.com/studio/pusula-site',
    SearchLatestDate: '2026-11-28',
    SyncedDate: '2026-12-01T05:45:00Z',
    SyncError: null,
    ...overrides,
  }
}

const blog = () =>
  marketingSite({
    Id: 12,
    AppId: null,
    Name: 'Studio blog',
    Url: 'https://blog.example',
    ProjectId: 'studio-blog',
    ProjectName: 'Studio blog',
    SearchLatestDate: null,
  })

export function marketingProject(overrides: Partial<MarketingProjectDto>): MarketingProjectDto {
  return {
    ProjectId: null,
    AppId: null,
    SiteId: null,
    PackageGroupId: null,
    PackageId: null,
    Name: 'Rota',
    IconUrl: null,
    Apps: [],
    Sites: [],
    Packages: [],
    Figures: marketingFigures(),
    ...overrides,
  }
}

/** A web product put together from a site and two packages. */
export const rota = () =>
  marketingProject({
    ProjectId: 5,
    Sites: [marketingSite({ Id: 14, AppId: null, Name: 'Rota web', Url: 'https://rota.example', ProjectId: 'rota-web' })],
    Packages: [
      { Id: 31, Name: 'rota-cli', Registry: 1 },
      { Id: 32, Name: 'Rota.Client', Registry: 2 },
    ],
    Figures: marketingFigures({ Visits: figure(700, 500, 0.4), PackageDownloads: figure(2600, 2000, 0.3) }),
  })

const pusulaFigures = () =>
  marketingFigures({
    Visits: figure(1200, 1000, 0.2),
    SearchClicks: figure(340, 400, -0.15),
    SearchImpressions: figure(9100, 8000, 0.1375),
    SearchPosition: figure(8.4, 9.1),
    StorePageViews: figure(5900, 5500, 0.0727),
    Downloads: figure(410, 400, 0.025),
    Revenue: figure(2100, 1700, 0.235),
  })

export function marketingOverview(overrides: Partial<MarketingOverviewDto> = {}): MarketingOverviewDto {
  return {
    From: '2026-11-01',
    To: '2026-11-30',
    PreviousFrom: '2026-10-02',
    PreviousTo: '2026-10-31',
    Currency: 'USD',
    HasConnection: true,
    HasRevenueSource: true,
    SearchThrough: '2026-11-28',
    Totals: { ...pusulaFigures(), Visits: figure(1500, 1250, 0.2) },
    Daily: [
      { Date: '2026-11-29', Visits: 48, SearchClicks: null, Downloads: 14, PackageDownloads: null, Revenue: 70 },
      { Date: '2026-11-30', Visits: 52, SearchClicks: null, Downloads: 11, PackageDownloads: null, Revenue: 65 },
    ],
    Projects: [
      marketingProject({
        AppId: 101,
        Name: 'Pusula',
        Apps: [{ Id: 101, Name: 'Pusula', IconUrl: null }],
        Sites: [marketingSite()],
        Figures: pusulaFigures(),
      }),
      marketingProject({
        AppId: 103,
        Name: 'Mola',
        Apps: [{ Id: 103, Name: 'Mola', IconUrl: null }],
        Figures: marketingFigures({ Downloads: figure(90, 90, 0) }),
      }),
      marketingProject({
        SiteId: 12,
        Name: 'Studio blog',
        Sites: [blog()],
        Figures: marketingFigures({ Visits: figure(300, 250, 0.2) }),
      }),
    ],
    ...overrides,
  }
}

export function marketingDetail(overrides: Partial<MarketingProjectDetailDto> = {}): MarketingProjectDetailDto {
  const overview = marketingOverview()
  return {
    From: overview.From,
    To: overview.To,
    Currency: 'USD',
    SearchThrough: overview.SearchThrough,
    Project: overview.Projects[0],
    Daily: overview.Daily,
    Sites: [
      {
        Site: marketingSite(),
        Figures: pusulaFigures(),
        Engagement: { PagesPerVisit: 2.4, BounceRate: 0.46, VisitSeconds: 83 },
        Highlights: {
          From: '2026-11-03',
          To: '2026-11-30',
          Referrers: [
            { Name: 'news.example', Count: 640, Impressions: null, Position: null },
            { Name: null, Count: 310, Impressions: null, Position: null },
          ],
          Queries: [{ Name: 'offline map app', Count: 88, Impressions: 2100, Position: 6.3 }],
          Pages: [{ Name: 'https://pusula.example/guides', Count: 45, Impressions: 900, Position: 9.4 }],
        },
      },
    ],
    Packages: [],
    ...overrides,
  }
}

export function marketingParts(): MarketingProjectsDto {
  return {
    Projects: [{ Id: 5, Name: 'Rota' }],
    Parts: [
      { Kind: MarketingPartKind.App, Id: 101, Name: 'Pusula', Url: null, Registry: null, ProjectId: null },
      { Kind: MarketingPartKind.App, Id: 103, Name: 'Mola', Url: null, Registry: null, ProjectId: null },
      { Kind: MarketingPartKind.Site, Id: 12, Name: 'Studio blog', Url: 'https://blog.example', Registry: null, ProjectId: null },
      { Kind: MarketingPartKind.Site, Id: 14, Name: 'Rota web', Url: 'https://rota.example', Registry: null, ProjectId: 5 },
      { Kind: MarketingPartKind.Package, Id: 31, Name: 'rota-cli', Url: null, Registry: 1, ProjectId: 5 },
    ],
  }
}

export const marketingState: {
  overview: MarketingOverviewDto
  detail: MarketingProjectDetailDto
  sources: MarketingSourcesDto
  projects: OpenPanelProjectDto[]
  parts: MarketingProjectsDto
} = {
  overview: marketingOverview(),
  detail: marketingDetail(),
  sources: { Connection: null, Sites: [] },
  projects: [],
  parts: marketingParts(),
}

export const marketingHandlers: HttpHandler[] = [
  endpoint('get', '/marketing/overview', () => Response.json(envelope(marketingState.overview))),
  endpoint('get', '/marketing/project', () => Response.json(envelope(marketingState.detail))),
  endpoint('get', '/marketing/projects', () => Response.json(envelope(marketingState.parts))),
  endpoint('put', '/marketing/project', ({ body }) => {
    const request = body as MarketingProjectInput
    return request.Name === 'Taken'
      ? errorResponse('MarketingProjectExists', 'Bu adda bir proje zaten var.', 409)
      : Response.json(envelope({ Id: request.ProjectId ?? 6, Name: request.Name }))
  }),
  endpoint('delete', '/marketing/project', () => Response.json(envelope(1))),
  endpoint('get', '/marketing/sources', () => Response.json(envelope(marketingState.sources))),
  endpoint('post', '/marketing/sync', () => Response.json(envelope([48901]))),
  endpoint('put', '/marketing/openpanel/connection', ({ body }) => {
    const request = body as { BaseUrl: string; ClientId: string; ClientSecret?: string; FollowProjects: boolean }
    if (request.ClientSecret === 'wrong') {
      return errorResponse('OpenPanelClientRejected', 'OpenPanel bu istemciyi kabul etmedi.')
    }
    const connection = openPanelConnection({
      BaseUrl: request.BaseUrl,
      ClientId: request.ClientId,
      FollowProjects: request.FollowProjects,
    })
    marketingState.sources = { ...marketingState.sources, Connection: connection }
    marketingState.overview = { ...marketingState.overview, HasConnection: true }
    return Response.json(envelope(connection))
  }),
  endpoint('delete', '/marketing/openpanel/connection', () => {
    marketingState.sources = { ...marketingState.sources, Connection: null }
    marketingState.overview = { ...marketingState.overview, HasConnection: false }
    return Response.json(envelope(1))
  }),
  endpoint('get', '/marketing/openpanel/projects', () => Response.json(envelope(marketingState.projects))),
  endpoint('put', '/marketing/site', ({ body }) => {
    const request = body as { SiteId?: number; AppId?: number; Name: string; Url?: string; ProjectId: string }
    const site = marketingSite({
      Id: request.SiteId ?? 13,
      AppId: request.AppId ?? null,
      Name: request.Name,
      Url: request.Url ?? null,
      ProjectId: request.ProjectId,
    })
    marketingState.sources = {
      ...marketingState.sources,
      Sites: [...marketingState.sources.Sites.filter((item) => item.Id !== site.Id), site],
    }
    return Response.json(envelope(site))
  }),
  endpoint('delete', '/marketing/site', ({ body }) => {
    const { SiteId: id } = body as { SiteId: number }
    marketingState.sources = { ...marketingState.sources, Sites: marketingState.sources.Sites.filter((site) => site.Id !== id) }
    return Response.json(envelope(id))
  }),
]

export function setupMarketingApi(): void {
  beforeEach(() => {
    marketingState.overview = marketingOverview()
    marketingState.detail = marketingDetail()
    marketingState.parts = marketingParts()
    marketingState.sources = { Connection: openPanelConnection(), Sites: [marketingSite(), blog()] }
    marketingState.projects = [
      { Id: 'pusula-site', Name: 'Pusula web', Url: 'https://pusula.example', SiteId: 11 },
      { Id: 'studio-blog', Name: 'Studio blog', Url: 'https://blog.example', SiteId: 12 },
      { Id: 'mola-site', Name: 'Mola web', Url: 'https://mola.example', SiteId: null },
    ]
    server.use(...marketingHandlers)
  })
}
