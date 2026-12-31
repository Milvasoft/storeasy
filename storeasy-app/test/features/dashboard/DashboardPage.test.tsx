import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { ConnectionStatus, OrgRole } from '@/lib/api/types'
import { DashboardPage } from '@/features/dashboard/DashboardPage'
import { formatMoney, productTypeLabel, revenueFeedStatusView } from '@/features/dashboard/labels'
import { dashboardTr } from '@/features/dashboard/i18n'
import { RevenueProductType } from '@/features/dashboard/types'
import { MetricFeedStatus } from '@/features/store-metrics/types'
import { organization } from '../../support/factories'
import { renderWithProviders } from '../../support/render'
import { lastRequestTo, requestsTo, testState } from '../../support/state'
import {
  dashboardState,
  dashboardSummary,
  revenueCatConnection,
  revenueCatKeys,
  revenueSources,
  setupDashboardApi,
  subscriptionFigures,
} from '../../support/dashboard'

setupDashboardApi()

function render() {
  return renderWithProviders(<DashboardPage />, { route: '/dashboard', path: '/dashboard' })
}

describe('DashboardPage', () => {
  it('shows the KPIs of the last 30 days, each labelled by its source', async () => {
    render()

    const revenue = await screen.findByRole('region', { name: 'Gelir (net)' })
    expect(within(revenue).getByText('$2.450,50')).toBeInTheDocument()
    expect(within(revenue).getByRole('button', { name: /Kaynak: mağaza satış raporları/ })).toBeInTheDocument()
    expect(
      within(screen.getByRole('region', { name: 'İndirme' })).getByRole('button', { name: /Kaynak: mağaza performansı/ }),
    ).toBeInTheDocument()
    expect(within(screen.getByRole('region', { name: 'Ortalama puan' })).getByText('4,6')).toBeInTheDocument()
    const subscriptions = screen.getByRole('region', { name: 'Aktif abonelik' })
    expect(within(subscriptions).getByText('412')).toBeInTheDocument()
    expect(within(subscriptions).getByRole('button', { name: /Kaynak: RevenueCat/ })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Google Play gelirinin bir kısmı/ })).toBeInTheDocument()
    expect(lastRequestTo('/dashboard/summary')?.query).toMatchObject({ OrganizationId: '7', Days: '30' })
  })

  it('keeps RevenueCat apart from the store revenue', async () => {
    render()

    const revenueCat = await screen.findByRole('region', { name: 'RevenueCat' })
    expect(within(revenueCat).getByRole('button', { name: 'Mağaza raporlarından ayrı gösterilir, onlara eklenmez.' })).toBeInTheDocument()
    expect(within(revenueCat).getByText('MRR')).toBeInTheDocument()
    expect(within(revenueCat).getByText('$1.250,00')).toBeInTheDocument()
    expect(within(revenueCat).getByText('37')).toBeInTheDocument()
    expect(within(screen.getByRole('region', { name: 'Gelir (net)' })).queryByText('$1.250,00')).not.toBeInTheDocument()
  })

  it('shows the App Store subscriptions apart, in total, by app and by product', async () => {
    const summary = dashboardSummary({ RevenueCat: null })
    dashboardState.summary = {
      ...summary,
      Subscriptions: subscriptionFigures({
        Events: [{ Name: 'Renew', Quantity: 160 }],
        Products: [
          {
            Id: '6600000001',
            Name: 'Pro Monthly',
            AppId: 101,
            Duration: '1 Month',
            ActiveSubscriptions: 190,
            ActiveTrials: 31,
            PaidOffers: 14,
            BillingRetry: 6,
            GracePeriod: 2,
            MrrProceeds: 800,
            MrrSales: 1100,
          },
        ],
      }),
      Apps: [
        { ...summary.Apps[0], Subscriptions: subscriptionFigures({ ActiveSubscriptions: 170, TrialConversion: 0.5, MrrProceeds: 700 }) },
        {
          ...summary.Apps[1],
          Subscriptions: subscriptionFigures({ ActiveSubscriptions: 50, TrialConversion: null, Churn: null, MrrProceeds: null }),
        },
      ],
    }
    render()

    const card = await screen.findByRole('region', { name: 'App Store abonelikleri' })
    expect(within(card).getByRole('button', { name: /Onlara eklenmez/ })).toBeInTheDocument()
    expect(within(card).getByText('$910,50')).toBeInTheDocument()
    expect(within(card).getByText('$1.300,75')).toBeInTheDocument()
    expect(within(card).getByText('%45')).toBeInTheDocument()
    expect(within(card).getByText('6 / 2')).toBeInTheDocument()
    expect(within(card).getByText(/5 abonelik MRR tahmininde yok/)).toBeInTheDocument()
    const byApp = within(card).getByRole('table', { name: 'Uygulamaya göre abonelikler' })
    expect(
      within(within(byApp).getByRole('rowheader', { name: 'Pusula' }).closest('tr') as HTMLElement).getByText('170'),
    ).toBeInTheDocument()
    const products = within(card).getByRole('table', { name: 'Abonelik ürünleri' })
    expect(within(products).getByRole('rowheader', { name: 'Pro Monthly' })).toBeInTheDocument()
    expect(within(card).getByText('Renew')).toBeInTheDocument()
    const tile = screen.getByRole('region', { name: 'Aktif abonelik' })
    expect(within(tile).getByText('220')).toBeInTheDocument()
    expect(within(tile).getByRole('button', { name: /Kaynak: App Store abonelik raporları/ })).toBeInTheDocument()
    expect(within(screen.getByRole('region', { name: 'Gelir (net)' })).getByText('$2.450,50')).toBeInTheDocument()
  })

  it('shows no subscriptions card for an organization without subscriptions', async () => {
    render()

    expect(await screen.findByRole('region', { name: 'Gelir (net)' })).toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'App Store abonelikleri' })).not.toBeInTheDocument()
  })

  it('lists every app with its revenue, change, version state and rejections', async () => {
    render()

    const apps = await screen.findByRole('region', { name: 'Uygulamalar' })
    const link = within(apps).getByRole('link', { name: 'Pusula uygulamasını aç' })
    expect(link).toHaveAttribute('href', '/apps/101/store-performance')
    const row = link.closest('tr') as HTMLElement
    expect(within(row).getByText('$2.100,00')).toBeInTheDocument()
    expect(within(row).getByText('Önceki döneme göre %23,5 fazla')).toBeInTheDocument()
    expect(within(row).getByText('2.4.0 İnceleme sırasında')).toBeInTheDocument()
    expect(within(row).getByRole('link', { name: '1' })).toHaveAttribute('href', '/apps/101/rejections')
    const headers = within(apps).getAllByRole('columnheader')
    expect(headers.find((header) => header.textContent === 'Gelir')).toHaveClass('text-right')
    expect(within(apps).getByText('Sürüm durumu yok')).toBeInTheDocument()
  })

  it('lists what needs attention with a link to each', async () => {
    render()

    const attention = await screen.findByRole('region', { name: 'İlgilenmen gerekenler' })
    expect(within(attention).getByRole('link', { name: 'Pusula' })).toHaveAttribute('href', '/apps/101/rejections/9')
    expect(within(attention).getByRole('link', { name: 'Satış raporlarını oku' })).toHaveAttribute('href', '/activity/jobs/48800')
    expect(within(attention).getByRole('link', { name: '3 açık paket uyarısı' })).toHaveAttribute('href', '/registries')
    expect(within(attention).getByText(/Anahtarın süresi/)).toBeInTheDocument()
    expect(within(attention).getByText('Başarısız iş')).toBeInTheDocument()
  })

  it('reads again for another period', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: '7 gün' }))

    await waitFor(() => expect(lastRequestTo('/dashboard/summary')?.query).toMatchObject({ Days: '7' }))
  })

  it('charts one app when picked', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Uygulama' }))
    await user.click(await screen.findByRole('option', { name: 'Defter' }))

    expect(await screen.findByRole('img', { name: /Defter için günlük Gelir/ })).toBeInTheDocument()
  })

  it('says where revenue comes from when no sales report is set up', async () => {
    dashboardState.summary = dashboardSummary({ HasRevenueSource: false, RevenueCat: null })
    render()

    expect(await screen.findByText(/Gelir mağazaların satış raporlarından gelir/)).toBeInTheDocument()
    expect(within(screen.getByRole('region', { name: 'Gelir (net)' })).getByText('Henüz satış raporu kaynağı yok')).toBeInTheDocument()
  })

  it('queues a read of the sales reports now', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Şimdi çek' }))

    await waitFor(() => expect(lastRequestTo('/dashboard/revenue/sync')?.body).toEqual({ OrganizationId: 7 }))
  })
})

describe('DashboardPage revenue sources', () => {
  it('shows each store source, Microsoft as not supported', async () => {
    render()

    const sources = await screen.findByRole('region', { name: 'Gelir kaynakları' })
    expect(await within(sources).findByText(/Microsoft Store'un resmi bir gelir API'si yok/)).toBeInTheDocument()
    expect(within(sources).getByText(/pubsite_prod_rev_01234567890987654321 rapor paketinden okunur/)).toBeInTheDocument()
    expect(within(sources).getByText('Kurulum gerekli')).toBeInTheDocument()
  })

  it('saves the App Store vendor number', async () => {
    const { user } = render()

    const input = await screen.findByRole('textbox', { name: 'Satıcı numarası' })
    await user.type(input, '85012345')
    await user.click(screen.getByRole('button', { name: 'Kaydet' }))

    await waitFor(() =>
      expect(lastRequestTo('/dashboard/revenue/vendor-number')?.body).toEqual({
        OrganizationId: 7,
        ConnectionId: 11,
        VendorNumber: '85012345',
      }),
    )
    expect(await screen.findByText('Satıcı numarası kaydedildi. Satış raporları okunuyor.')).toBeInTheDocument()
  })

  it("shows the store's answer to an invalid vendor number", async () => {
    const { user } = render()

    await user.type(await screen.findByRole('textbox', { name: 'Satıcı numarası' }), '12ab')
    await user.click(screen.getByRole('button', { name: 'Kaydet' }))

    expect(await screen.findByText('Satıcı numarası 5 ile 12 haneli bir sayıdır.')).toBeInTheDocument()
  })

  it('tells how to fix a key without the sales role', async () => {
    dashboardState.sources = revenueSources({
      Feeds: [
        { ...revenueSources().Feeds[0], Status: MetricFeedStatus.AccessDenied, LastError: '403 FORBIDDEN', VendorNumber: '85012345' },
      ],
    })
    render()

    expect(await screen.findByText(/anahtara Sales, Finance veya Admin rolü ver/)).toBeInTheDocument()
    expect(screen.getByText('403 FORBIDDEN')).toBeInTheDocument()
  })

  it('notes subscription reports that could not be read without calling the feed broken', async () => {
    dashboardState.sources = revenueSources({
      Feeds: [
        {
          ...revenueSources().Feeds[0],
          Status: MetricFeedStatus.Active,
          VendorNumber: '85012345',
          SubscriptionError: '400 The version parameter is invalid.',
        },
      ],
    })
    render()

    expect(await screen.findByText(/Abonelik raporları okunamadı/)).toBeInTheDocument()
    expect(screen.getByText('400 The version parameter is invalid.')).toBeInTheDocument()
    expect(screen.getByText('Etkin')).toBeInTheDocument()
  })

  it('changes the reporting currency', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Raporlama para birimi' }))
    await user.click(await screen.findByRole('option', { name: 'TRY' }))

    await waitFor(() => expect(lastRequestTo('/dashboard/revenue/currency')?.body).toEqual({ OrganizationId: 7, Currency: 'TRY' }))
  })

  it('verifies and saves a RevenueCat key, showing only its fingerprint', async () => {
    const { user } = render()

    await user.type(await screen.findByLabelText('Gizli API anahtarı (v2)'), 'sk_live_secret')
    await user.click(screen.getByRole('button', { name: 'Doğrula ve kaydet' }))

    await waitFor(() =>
      expect(lastRequestTo('/dashboard/revenuecat/connection')?.body).toEqual({ OrganizationId: 7, Key: 'sk_live_secret' }),
    )
    expect(await screen.findByText('Anahtar a1b2c3d4')).toBeInTheDocument()
    expect(screen.queryByDisplayValue('sk_live_secret')).not.toBeInTheDocument()
  })

  it('removes the RevenueCat key only after the confirmation', async () => {
    dashboardState.sources = revenueSources(revenueCatKeys(revenueCatConnection(), revenueCatConnection({ Id: 32, Name: 'Defter' })))
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Defter anahtarını kaldır' }))
    const dialog = await screen.findByRole('alertdialog', { name: 'RevenueCat anahtarı kaldırılsın mı?' })
    expect(requestsTo('/dashboard/revenuecat/connection').find((request) => request.method === 'DELETE')).toBeUndefined()
    await user.click(within(dialog).getByRole('button', { name: 'Kaldır' }))

    await waitFor(() =>
      expect(requestsTo('/dashboard/revenuecat/connection').find((request) => request.method === 'DELETE')?.body).toEqual({
        OrganizationId: 7,
        ConnectionId: 32,
      }),
    )
    await waitFor(() => expect(screen.queryByRole('listitem', { name: 'Defter' })).not.toBeInTheDocument())
    expect(screen.getByRole('listitem', { name: 'Pusula' })).toBeInTheDocument()
  })

  it('adds a second named RevenueCat key next to the first', async () => {
    dashboardState.sources = revenueSources(revenueCatKeys(revenueCatConnection()))
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Anahtar ekle' }))
    await user.type(screen.getByLabelText('Ad'), 'Defter')
    await user.type(screen.getByLabelText('Gizli API anahtarı (v2)'), 'sk_other_secret')
    await user.click(screen.getByRole('button', { name: 'Doğrula ve kaydet' }))

    await waitFor(() =>
      expect(lastRequestTo('/dashboard/revenuecat/connection')?.body).toEqual({
        OrganizationId: 7,
        Name: 'Defter',
        Key: 'sk_other_secret',
      }),
    )
    expect(await screen.findByRole('listitem', { name: 'Defter' })).toBeInTheDocument()
    expect(screen.getByRole('listitem', { name: 'Pusula' })).toBeInTheDocument()
  })

  it('renames a RevenueCat key without asking for it again, and shows a taken name', async () => {
    dashboardState.sources = revenueSources(revenueCatKeys(revenueCatConnection(), revenueCatConnection({ Id: 32, Name: 'Defter' })))
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Pusula anahtarını değiştir' }))
    const row = screen.getByRole('listitem', { name: 'Pusula' })
    await user.clear(within(row).getByLabelText('Ad'))
    await user.type(within(row).getByLabelText('Ad'), 'Defter')
    await user.click(within(row).getByRole('button', { name: 'Kaydet' }))
    expect(await screen.findByText('Bu adla bir RevenueCat bağlantısı zaten var.')).toBeInTheDocument()
    await user.type(within(row).getByLabelText('Ad'), ' 2')
    await user.click(within(row).getByRole('button', { name: 'Kaydet' }))

    await waitFor(() =>
      expect(lastRequestTo('/dashboard/revenuecat/connection')?.body).toEqual({ OrganizationId: 7, ConnectionId: 31, Name: 'Defter 2' }),
    )
    expect(await screen.findByRole('listitem', { name: 'Defter 2' })).toBeInTheDocument()
  })

  it('shows which RevenueCat key fails and the apps each one feeds', async () => {
    dashboardState.sources = revenueSources({
      ...revenueCatKeys(
        revenueCatConnection({ Status: ConnectionStatus.Rejected, LastVerifyError: 'RevenueCat answered 401' }),
        revenueCatConnection({ Id: 32, Name: 'Defter' }),
      ),
      RevenueCatLinks: [
        { Id: 'proj2', Name: 'Defter app', AppId: 102, ConnectionId: 32, ConnectionName: 'Defter', SyncedDate: null, SyncError: null },
      ],
    })
    render()

    const failing = await screen.findByRole('listitem', { name: 'Pusula' })
    expect(within(failing).getByText('RevenueCat answered 401')).toBeInTheDocument()
    const working = screen.getByRole('listitem', { name: 'Defter' })
    expect(within(working).queryByText(/okunamadı/)).not.toBeInTheDocument()
    expect(await within(working).findByText('Defter için Defter app')).toBeInTheDocument()
  })

  it('leaves fetching and the sources to the roles that may change them', async () => {
    testState.organizations = [organization({ Role: OrgRole.Viewer })]
    render()

    expect(await screen.findByRole('button', { name: 'Şimdi çek' })).toBeDisabled()
    expect(await screen.findByText('Satıcı numarasını yalnızca bağlantıları yöneten üyeler değiştirebilir.')).toBeInTheDocument()
    expect(screen.queryByLabelText('Gizli API anahtarı (v2)')).not.toBeInTheDocument()
  })
})

describe('dashboard helpers', () => {
  it('formats money in the reporting currency and labels every product type and feed status', () => {
    expect(formatMoney(1234.5, 'TRY', 'tr')).toBe('₺1.234,50')
    expect(formatMoney(null, 'USD', 'en')).toBe('-')
    expect(Object.values(RevenueProductType).map((type) => productTypeLabel(type, dashboardTr))).toEqual([
      'Ücretli uygulama',
      'Uygulama içi satın alma',
      'Abonelik',
      'Diğer',
    ])
    expect(productTypeLabel('Subscription', dashboardTr)).toBe('Abonelik')
    const labels = Object.values(MetricFeedStatus).map((status) => revenueFeedStatusView(status, dashboardTr).label)
    expect(new Set(labels).size).toBe(Object.values(MetricFeedStatus).length)
  })
})
