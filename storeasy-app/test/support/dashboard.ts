import type { HttpHandler } from 'msw'
import { beforeEach } from 'vitest'
import { ConnectionStatus, StoreKind } from '@/lib/api/types'
import { MetricFeedStatus } from '@/features/store-metrics/types'
import type {
  DashboardDto,
  DashboardFigureDto,
  RevenueCatConnectionDto,
  RevenueCatFiguresDto,
  RevenueCatProjectDto,
  RevenueReportDto,
  RevenueSourcesDto,
  SubscriptionFiguresDto,
} from '@/features/dashboard/types'
import { errorResponse, endpoint, envelope } from './handlers'
import { server } from './server'

// The dashboard and revenue fake backend (DashboardController): DTO builders typed with the screens' own contract, the
// data the handlers answer with, and one handler per endpoint of src/features/dashboard/api.ts (dashboardContract.test.ts
// checks the pairing).

export function figure(value: number | null, previous: number | null = null, change: number | null = null): DashboardFigureDto {
  return { Value: value, Previous: previous, Change: change }
}

export function revenueCatFigures(overrides: Partial<RevenueCatFiguresDto> = {}): RevenueCatFiguresDto {
  return {
    Date: '2026-11-30',
    Mrr: 1250,
    Revenue28Days: 1180,
    PeriodRevenue: 1300,
    ActiveSubscriptions: 412,
    ActiveTrials: 37,
    NewCustomers: 960,
    ...overrides,
  }
}

export function subscriptionFigures(overrides: Partial<SubscriptionFiguresDto> = {}): SubscriptionFiguresDto {
  return {
    Date: '2026-11-29',
    ActiveSubscriptions: 220,
    PreviousActiveSubscriptions: 200,
    ActiveTrials: 31,
    PaidOffers: 14,
    MarketingOptIns: 0,
    BillingRetry: 6,
    GracePeriod: 2,
    MrrProceeds: 910.5,
    MrrSales: 1300.75,
    MrrSubscriptions: 215,
    NewSubscriptions: 25,
    TrialStarts: 40,
    OfferStarts: 5,
    TrialConversions: 18,
    TrialConversion: 0.45,
    Renewals: 160,
    Cancellations: 21,
    TrialCancellations: 9,
    Reactivations: 3,
    Refunds: 1,
    Churn: 0.098,
    Events: [],
    Products: [],
    ...overrides,
  }
}

export function revenueCatConnection(overrides: Partial<RevenueCatConnectionDto> = {}): RevenueCatConnectionDto {
  return {
    Id: 31,
    Name: 'Pusula',
    Fingerprint: 'a1b2c3d4',
    Status: ConnectionStatus.Verified,
    LastVerifiedDate: '2026-12-01T09:00:00Z',
    LastVerifyError: null,
    ...overrides,
  }
}

/** The sources' RevenueCat part for these keys. */
export function revenueCatKeys(...connections: RevenueCatConnectionDto[]): Pick<RevenueSourcesDto, 'RevenueCat' | 'RevenueCatConnections'> {
  return { RevenueCat: connections[0] ?? null, RevenueCatConnections: connections }
}

export function dashboardSummary(overrides: Partial<DashboardDto> = {}): DashboardDto {
  return {
    From: '2026-11-01',
    To: '2026-11-30',
    PreviousFrom: '2026-10-02',
    PreviousTo: '2026-10-31',
    Currency: 'USD',
    Revenue: figure(2450.5, 2000, 0.22525),
    Units: figure(640, 600, 1 / 15),
    Downloads: figure(1800, 1500, 0.2),
    PageViews: figure(12000, 11000, 1 / 11),
    Conversion: figure(0.15, 0.136, 0.1),
    AverageRating: figure(4.6, 4.5, 0.022),
    NewReviews: figure(38, 30, 0.2667),
    RevenueCat: revenueCatFigures(),
    Subscriptions: null,
    RevenueEstimated: true,
    Unconverted: [],
    HasRevenueSource: true,
    Daily: [
      { Date: '2026-11-28', Revenue: 80, Downloads: 60, RevenueByApp: { '101': 70, '102': 10 }, DownloadsByApp: { '101': 50, '102': 10 } },
      { Date: '2026-11-29', Revenue: 95, Downloads: 64, RevenueByApp: { '101': 85, '102': 10 }, DownloadsByApp: { '101': 52, '102': 12 } },
      { Date: '2026-11-30', Revenue: 110, Downloads: 70, RevenueByApp: { '101': 90, '102': 20 }, DownloadsByApp: { '101': 55, '102': 15 } },
    ],
    Apps: [
      {
        AppId: 101,
        Name: 'Pusula',
        IconUrl: null,
        Revenue: figure(2100, 1700, 0.235),
        Downloads: figure(1500, 1200, 0.25),
        AverageRating: 4.7,
        NewReviews: 30,
        Versions: [
          { Store: StoreKind.Apple, Version: '2.4.0', State: 'READY_FOR_SALE', ChangedDate: '2026-11-20T10:00:00Z' },
          { Store: StoreKind.Google, Version: '2.4.0', State: 'WAITING_FOR_REVIEW', ChangedDate: '2026-11-29T10:00:00Z' },
        ],
        OpenRejections: 1,
        LastReleaseDate: '2026-11-20T10:00:00Z',
        RevenueCat: revenueCatFigures(),
        Subscriptions: null,
      },
      {
        AppId: 102,
        Name: 'Defter',
        IconUrl: null,
        Revenue: figure(350.5, 300, 0.1683),
        Downloads: figure(300, 300, 0),
        AverageRating: null,
        NewReviews: 8,
        Versions: [],
        OpenRejections: 0,
        LastReleaseDate: null,
        RevenueCat: null,
        Subscriptions: null,
      },
    ],
    Attention: [
      {
        Kind: 'rejection',
        Title: 'Pusula',
        Detail: 'Apple 2.4.1',
        AppId: 101,
        Link: '/apps/101/rejections/9',
        Date: '2026-11-29T08:00:00Z',
        Severity: 'danger',
      },
      {
        Kind: 'job',
        Title: 'SyncRevenue',
        Detail: 'The API key needs the Sales, Finance or Admin role.',
        AppId: null,
        Link: '/activity/jobs/48800',
        Date: '2026-11-30T05:31:00Z',
        Severity: 'danger',
      },
      {
        Kind: 'credential',
        Title: 'Play hizmet hesabı',
        Detail: 'expiring',
        AppId: null,
        Link: '/connections',
        Date: '2026-12-20T00:00:00Z',
        Severity: 'warning',
      },
      { Kind: 'package', Title: '3', Detail: null, AppId: null, Link: '/registries', Date: '2026-11-28T00:00:00Z', Severity: 'warning' },
    ],
    ...overrides,
  }
}

export function revenueReport(overrides: Partial<RevenueReportDto> = {}): RevenueReportDto {
  return {
    From: '2026-11-01',
    To: '2026-11-30',
    Currency: 'USD',
    Proceeds: 2100,
    PreviousProceeds: 1700,
    ProceedsChange: 0.235,
    Sales: 3000,
    Units: 520,
    Estimated: false,
    Unconverted: [],
    Daily: [
      { Date: '2026-11-29', Proceeds: 85, Sales: 120, Units: 20, ByApp: { '101': 85 } },
      { Date: '2026-11-30', Proceeds: 90, Sales: 130, Units: 22, ByApp: { '101': 90 } },
    ],
    ByCountry: [
      { Key: 'TR', Label: null, Proceeds: 1500, Sales: 2100, Units: 400 },
      { Key: 'DE', Label: null, Proceeds: 600, Sales: 900, Units: 120 },
    ],
    ByProductType: [
      { Key: 'Subscription', Label: null, Proceeds: 1800, Sales: 2600, Units: 300 },
      { Key: 'InApp', Label: null, Proceeds: 300, Sales: 400, Units: 220 },
    ],
    ByApp: [],
    ByStore: [],
    PreviousByApp: [],
    PreviousUnits: 480,
    RevenueCat: null,
    RevenueCatByApp: { '101': revenueCatFigures() },
    Subscriptions: null,
    SubscriptionsByApp: {},
    ...overrides,
  }
}

export function revenueSources(overrides: Partial<RevenueSourcesDto> = {}): RevenueSourcesDto {
  return {
    ReportingCurrency: 'USD',
    ReportingCurrencies: ['USD', 'EUR', 'TRY'],
    Feeds: [
      {
        ConnectionId: 11,
        ConnectionName: 'Şirket anahtarı',
        Store: StoreKind.Apple,
        Status: MetricFeedStatus.NeedsSetup,
        VendorNumber: null,
        ReportBucket: null,
        LastSucceededDate: null,
        LatestDataDate: null,
        LastError: null,
        SubscriptionLatestDate: null,
        SubscriptionError: null,
        Supported: true,
      },
      {
        ConnectionId: 12,
        ConnectionName: 'Play hizmet hesabı',
        Store: StoreKind.Google,
        Status: MetricFeedStatus.Active,
        VendorNumber: null,
        ReportBucket: 'pubsite_prod_rev_01234567890987654321',
        LastSucceededDate: '2026-11-30T05:31:00Z',
        LatestDataDate: '2026-11-29',
        LastError: null,
        SubscriptionLatestDate: null,
        SubscriptionError: null,
        Supported: true,
      },
      {
        ConnectionId: 13,
        ConnectionName: 'Partner Center',
        Store: StoreKind.Microsoft,
        Status: MetricFeedStatus.NotEnabled,
        VendorNumber: null,
        ReportBucket: null,
        LastSucceededDate: null,
        LatestDataDate: null,
        LastError: null,
        SubscriptionLatestDate: null,
        SubscriptionError: null,
        Supported: false,
      },
    ],
    RevenueCat: null,
    RevenueCatConnections: [],
    RevenueCatLinks: [],
    RatesDate: '2026-11-30',
    ...overrides,
  }
}

/** What the handlers answer; reset before every test. */
export const dashboardState: {
  summary: DashboardDto
  revenue: RevenueReportDto
  sources: RevenueSourcesDto
  projects: RevenueCatProjectDto[]
} = { summary: dashboardSummary(), revenue: revenueReport(), sources: revenueSources(), projects: [] }

export const dashboardHandlers: HttpHandler[] = [
  endpoint('get', '/dashboard/summary', () => Response.json(envelope(dashboardState.summary))),
  endpoint('get', '/dashboard/revenue', () => Response.json(envelope(dashboardState.revenue))),
  endpoint('get', '/dashboard/revenue/sources', () => Response.json(envelope(dashboardState.sources))),
  endpoint('post', '/dashboard/revenue/sync', () => Response.json(envelope([48801, 48802]))),
  endpoint('put', '/dashboard/revenue/vendor-number', ({ body }) => {
    const request = body as { ConnectionId: number; VendorNumber: string }
    const value = request.VendorNumber.trim()
    if (value && !/^\d{5,12}$/.test(value)) {
      return errorResponse('VendorNumberInvalid', 'Satıcı numarası 5 ile 12 haneli bir sayıdır.')
    }
    dashboardState.sources = {
      ...dashboardState.sources,
      Feeds: dashboardState.sources.Feeds.map((feed) =>
        feed.ConnectionId === request.ConnectionId ? { ...feed, VendorNumber: value || null, Status: MetricFeedStatus.Waiting } : feed,
      ),
    }
    return Response.json(envelope(value || null))
  }),
  endpoint('put', '/dashboard/revenue/currency', ({ body }) => {
    const request = body as { Currency: string }
    dashboardState.sources = { ...dashboardState.sources, ReportingCurrency: request.Currency }
    return Response.json(envelope(request.Currency))
  }),
  endpoint('post', '/dashboard/revenuecat/connection', ({ body }) => {
    const request = body as { ConnectionId?: number; Name?: string; Key?: string }
    const connections = dashboardState.sources.RevenueCatConnections
    const existing = connections.find((item) => item.Id === request.ConnectionId)
    if (request.Key ? !request.Key.startsWith('sk_') : !existing) {
      return errorResponse('RevenueCatKeyInvalid', 'Gizli bir RevenueCat API anahtarı (v2) gir.')
    }
    if (request.Name && connections.some((item) => item !== existing && item.Name === request.Name)) {
      return errorResponse('RevenueCatNameTaken', 'Bu adla bir RevenueCat bağlantısı zaten var.', 409)
    }
    const connection = existing
      ? { ...existing, Name: request.Name ?? existing.Name }
      : revenueCatConnection({ Id: 31 + connections.length, Name: request.Name ?? 'RevenueCat' })
    dashboardState.sources = {
      ...dashboardState.sources,
      ...revenueCatKeys(...(existing ? connections.map((item) => (item === existing ? connection : item)) : [...connections, connection])),
    }
    return Response.json(envelope(connection))
  }),
  endpoint('delete', '/dashboard/revenuecat/connection', ({ body }) => {
    const { ConnectionId: id } = body as { ConnectionId: number }
    dashboardState.sources = {
      ...dashboardState.sources,
      ...revenueCatKeys(...dashboardState.sources.RevenueCatConnections.filter((item) => item.Id !== id)),
      RevenueCatLinks: dashboardState.sources.RevenueCatLinks.filter((link) => link.ConnectionId !== id),
    }
    return Response.json(envelope(1))
  }),
  endpoint('get', '/dashboard/revenuecat/projects', () => Response.json(envelope(dashboardState.projects))),
  endpoint('put', '/dashboard/revenuecat/project', ({ body }) => {
    const request = body as { AppId: number; ProjectId: string }
    const project = dashboardState.projects.find((item) => item.Id === request.ProjectId)
    if (request.ProjectId && !project) {
      return errorResponse('RevenueCatProjectNotFound', 'Proje bulunamadı.', 404)
    }
    const links = dashboardState.sources.RevenueCatLinks.filter((link) => link.AppId !== request.AppId)
    dashboardState.sources = {
      ...dashboardState.sources,
      RevenueCatLinks: project ? [...links, { ...project, AppId: request.AppId }] : links,
    }
    return Response.json(envelope(project ? { ...project, AppId: request.AppId } : null))
  }),
]

export function setupDashboardApi(): void {
  beforeEach(() => {
    dashboardState.summary = dashboardSummary()
    dashboardState.revenue = revenueReport()
    dashboardState.sources = revenueSources()
    dashboardState.projects = []
    server.use(...dashboardHandlers)
  })
}
