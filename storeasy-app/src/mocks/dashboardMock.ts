import { http, HttpResponse, type HttpHandler } from 'msw'

// The dev mock's dashboard and revenue endpoints (DashboardController): sample numbers for the demo apps, no
// subscription reports, no RevenueCat key and no settings stored.

const BASE = '*/api/v1.0'

function envelope<T>(data: T) {
  return HttpResponse.json({ isSuccess: true, statusCode: 200, messages: [], data })
}

function refuse(key: string, message: string, status: number) {
  return HttpResponse.json({ isSuccess: false, statusCode: status, messages: [{ key, message, type: 3 }], data: null }, { status })
}

const notInDemo = () => refuse('FeatureDisabled', 'Not available in the demo.', 503)

function day(offset: number): string {
  const date = new Date()
  date.setUTCDate(date.getUTCDate() - offset)
  return date.toISOString().slice(0, 10)
}

function figure(value: number | null, previous: number | null) {
  return { Value: value, Previous: previous, Change: value != null && previous ? (value - previous) / previous : null }
}

const DAYS = 30
const daily = Array.from({ length: DAYS }, (_, index) => {
  const offset = DAYS - index
  const pusula = 60 + ((index * 7) % 25)
  const mola = 8 + ((index * 3) % 6)
  const downloads = 40 + ((index * 11) % 30)
  return {
    Date: day(offset),
    Revenue: pusula + mola,
    Downloads: downloads + 12,
    RevenueByApp: { '101': pusula, '103': mola },
    DownloadsByApp: { '101': downloads, '103': 12 },
  }
})
const pusulaRevenue = daily.reduce((sum, item) => sum + item.RevenueByApp['101'], 0)
const molaRevenue = daily.reduce((sum, item) => sum + item.RevenueByApp['103'], 0)

const summary = {
  From: day(DAYS),
  To: day(1),
  PreviousFrom: day(DAYS * 2),
  PreviousTo: day(DAYS + 1),
  Currency: 'USD',
  Revenue: figure(pusulaRevenue + molaRevenue, 1900),
  Units: figure(610, 560),
  Downloads: figure(
    daily.reduce((sum, item) => sum + item.Downloads, 0),
    1500,
  ),
  PageViews: figure(11800, 11000),
  Conversion: figure(0.15, 0.14),
  AverageRating: figure(4.6, 4.5),
  NewReviews: figure(34, 29),
  RevenueCat: null,
  Subscriptions: null,
  RevenueEstimated: true,
  Unconverted: [],
  HasRevenueSource: true,
  Daily: daily,
  Apps: [
    {
      AppId: 101,
      Name: 'Pusula',
      IconUrl: null,
      Revenue: figure(pusulaRevenue, 1650),
      Downloads: figure(1500, 1250),
      AverageRating: 4.7,
      NewReviews: 28,
      Versions: [
        { Store: 1, Version: '2.3.1', State: 'READY_FOR_SALE', ChangedDate: `${day(12)}T10:00:00Z` },
        { Store: 2, Version: '2.3.0', State: 'WAITING_FOR_REVIEW', ChangedDate: `${day(2)}T10:00:00Z` },
      ],
      OpenRejections: 0,
      LastReleaseDate: `${day(12)}T10:00:00Z`,
      RevenueCat: null,
      Subscriptions: null,
    },
    {
      AppId: 103,
      Name: 'Mola',
      IconUrl: null,
      Revenue: figure(molaRevenue, 250),
      Downloads: figure(360, 360),
      AverageRating: 4.2,
      NewReviews: 6,
      Versions: [{ Store: 1, Version: '1.4.0', State: 'REJECTED', ChangedDate: `${day(3)}T10:00:00Z` }],
      OpenRejections: 1,
      LastReleaseDate: null,
      RevenueCat: null,
      Subscriptions: null,
    },
  ],
  Attention: [
    {
      Kind: 'rejection',
      Title: 'Mola',
      Detail: 'Apple 1.4.0',
      AppId: 103,
      Link: '/apps/103/rejections',
      Date: `${day(3)}T10:00:00Z`,
      Severity: 'danger',
    },
  ],
}

const sources = {
  ReportingCurrency: 'USD',
  ReportingCurrencies: ['USD', 'EUR', 'TRY', 'GBP'],
  Feeds: [
    {
      ConnectionId: 11,
      ConnectionName: 'App Store Connect',
      Store: 1,
      Status: 2,
      VendorNumber: '85012345',
      ReportBucket: null,
      LastSucceededDate: `${day(0)}T05:31:00Z`,
      LatestDataDate: day(1),
      LastError: null,
      SubscriptionLatestDate: null,
      SubscriptionError: null,
      Supported: true,
    },
  ],
  RevenueCat: null,
  RevenueCatConnections: [],
  RevenueCatLinks: [],
  RatesDate: day(1),
}

export const dashboardMockHandlers: HttpHandler[] = [
  http.get(`${BASE}/dashboard/summary`, () => envelope(summary)),
  http.get(`${BASE}/dashboard/revenue`, ({ request }) => {
    const appId = new URL(request.url).searchParams.get('AppId') ?? ''
    const rows = daily.map((item) => ({
      Date: item.Date,
      Proceeds: appId ? (item.RevenueByApp[appId as '101'] ?? 0) : item.Revenue,
      Sales: 0,
      Units: 0,
      ByApp: item.RevenueByApp,
    }))
    const proceeds = rows.reduce((sum, item) => sum + item.Proceeds, 0)
    return envelope({
      From: summary.From,
      To: summary.To,
      Currency: 'USD',
      Proceeds: proceeds,
      PreviousProceeds: proceeds * 0.9,
      ProceedsChange: proceeds ? 0.111 : null,
      Sales: proceeds / 0.7,
      Units: Math.round(proceeds / 4),
      Estimated: false,
      Unconverted: [],
      Daily: proceeds ? rows : [],
      ByCountry: proceeds ? [{ Key: 'TR', Label: null, Proceeds: proceeds, Sales: proceeds / 0.7, Units: Math.round(proceeds / 4) }] : [],
      ByProductType: proceeds
        ? [{ Key: 'Subscription', Label: null, Proceeds: proceeds, Sales: proceeds / 0.7, Units: Math.round(proceeds / 4) }]
        : [],
      ByApp: [],
      ByStore: [],
      PreviousByApp: [],
      PreviousUnits: 0,
      RevenueCat: null,
      RevenueCatByApp: {},
      Subscriptions: null,
      SubscriptionsByApp: {},
    })
  }),
  http.get(`${BASE}/dashboard/revenue/sources`, () => envelope(sources)),
  http.post(`${BASE}/dashboard/revenue/sync`, notInDemo),
  http.put(`${BASE}/dashboard/revenue/vendor-number`, notInDemo),
  http.put(`${BASE}/dashboard/revenue/currency`, notInDemo),
  http.post(`${BASE}/dashboard/revenuecat/connection`, notInDemo),
  http.delete(`${BASE}/dashboard/revenuecat/connection`, () => envelope(0)),
  http.get(`${BASE}/dashboard/revenuecat/projects`, () =>
    refuse('RevenueCatConnectionMissing', 'Add a RevenueCat key on the dashboard first.', 404),
  ),
  http.put(`${BASE}/dashboard/revenuecat/project`, notInDemo),
]
