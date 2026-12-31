import { http, HttpResponse, type HttpHandler } from 'msw'
import { StoreKind } from '@/lib/api/types'
import type { DownloadTotalsDto, StoreDownloadTotalDto, StoreMetricsSummaryDto } from '@/features/store-metrics/types'

// The sample figures of the store performance pages: downloads over all time and the summary of the last 30 days.

const BASE = '*/api/v1.0'

function envelope<T>(data: T) {
  return HttpResponse.json({ isSuccess: true, statusCode: 200, messages: [], data })
}

const store = (Store: StoreKind | null, Downloads: number, Since: string, Complete = true): StoreDownloadTotalDto => ({
  Store,
  Downloads,
  Since,
  Complete,
})

const APPS = [
  { AppId: 101, AppName: 'Pusula', Stores: [store(StoreKind.Apple, 48210, '2022-01-01'), store(StoreKind.Google, 91350, '2021-08-01')] },
  { AppId: 102, AppName: 'Defter', Stores: [store(StoreKind.Apple, 6120, '2024-01-01'), store(null, 84, '2026-12-01')] },
  { AppId: 103, AppName: 'Mola', Stores: [store(StoreKind.Chrome, 730, '2026-10-02', false)] },
]

function totals(stores: StoreDownloadTotalDto[]) {
  return {
    Downloads: stores.length === 0 ? null : stores.reduce((sum, item) => sum + (item.Downloads ?? 0), 0),
    Complete: stores.length > 0 && stores.every((item) => item.Complete),
    Since: stores.map((item) => item.Since ?? '').sort()[0] || null,
  }
}

function downloads(appId: number | null): DownloadTotalsDto {
  const apps = APPS.filter((app) => appId == null || app.AppId === appId).map((app) => ({ ...app, ...totals(app.Stores) }))
  const all = apps.flatMap((app) => app.Stores)
  const kinds = [...new Set(all.map((item) => item.Store))].sort((a, b) => (a ?? 99) - (b ?? 99))
  return {
    ...totals(all),
    Stores: kinds.map((kind) => ({ Store: kind, ...totals(all.filter((item) => item.Store === kind)) })),
    Apps: apps.sort((a, b) => (b.Downloads ?? 0) - (a.Downloads ?? 0)),
  }
}

const figures = (PageViews: number, Downloads: number) => ({
  Impressions: null,
  PageViews,
  Downloads,
  Redownloads: null,
  ConversionRate: Downloads / PageViews,
})

const summary: StoreMetricsSummaryDto = {
  From: '2026-12-01',
  To: '2026-12-30',
  Totals: figures(9400, 2210),
  Changes: { Impressions: null, PageViews: 0.08, Downloads: 0.12, Redownloads: null, ConversionRate: 0.03 },
  Apps: APPS.slice(0, 2).map((app, index) => ({
    AppId: app.AppId,
    AppName: app.AppName,
    Totals: index === 0 ? figures(8600, 2050) : figures(800, 160),
    Changes: { Impressions: null, PageViews: 0.08, Downloads: 0.12, Redownloads: null, ConversionRate: 0.03 },
  })),
}

export const storeMetricsMockHandlers: HttpHandler[] = [
  http.get(`${BASE}/store-metrics/downloads`, ({ request }) => {
    const appId = new URL(request.url).searchParams.get('AppId')
    return envelope(downloads(appId ? Number(appId) : null))
  }),
  http.get(`${BASE}/store-metrics/summary`, () => envelope(summary)),
]
