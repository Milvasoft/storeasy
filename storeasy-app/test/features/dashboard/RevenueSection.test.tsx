import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { ConnectionStatus, OrgRole } from '@/lib/api/types'
import { StoreMetricsPage } from '@/features/store-metrics/StoreMetricsPage'
import { setupContentApi } from '../../support/content'
import { setupImpactApi } from '../../support/asoImpact'
import { organization } from '../../support/factories'
import { renderWithProviders } from '../../support/render'
import { lastRequestTo, testState } from '../../support/state'
import { setupStoreMetricsApi } from '../../support/storeMetrics'
import { dashboardState, revenueReport, revenueSources, setupDashboardApi } from '../../support/dashboard'

setupContentApi()
setupStoreMetricsApi()
setupImpactApi()
setupDashboardApi()

const CONNECTED = { Id: 31, Fingerprint: 'a1b2c3d4', Status: ConnectionStatus.Verified, LastVerifiedDate: null, LastVerifyError: null }

function render() {
  return renderWithProviders(<StoreMetricsPage />, { route: '/apps/101/store-performance', path: '/apps/:appId/store-performance' })
}

describe('app revenue section', () => {
  it("shows the app's proceeds by country and product type over the tab's period", async () => {
    render()

    const revenue = await screen.findByRole('region', { name: 'Gelir' })
    const proceeds = await within(revenue).findByRole('region', { name: 'Net gelir' })
    expect(within(proceeds).getByText('$2.100,00')).toBeInTheDocument()
    expect(within(proceeds).getByText('Önceki döneme göre %23,5 fazla')).toBeInTheDocument()
    expect(within(revenue).getByRole('img', { name: /Günlük net gelir/ })).toBeInTheDocument()
    expect(
      within(screen.getByRole('region', { name: 'Ülkeye göre gelir' })).getByRole('rowheader', { name: 'Türkiye' }),
    ).toBeInTheDocument()
    expect(
      within(screen.getByRole('region', { name: 'Ürün türüne göre gelir' })).getByRole('rowheader', { name: 'Abonelik' }),
    ).toBeInTheDocument()
    expect(lastRequestTo('/dashboard/revenue')?.query).toMatchObject({ OrganizationId: '7', AppId: '101', Days: '30' })
  })

  it('shows the RevenueCat figures apart, labelled by their source', async () => {
    render()

    const revenueCat = await screen.findByRole('region', { name: 'RevenueCat' })
    expect(within(revenueCat).getByText('Mağaza raporlarından ayrı gösterilir, onlara eklenmez.')).toBeInTheDocument()
    expect(within(revenueCat).getByText('412')).toBeInTheDocument()
    expect(within(revenueCat).getByText(/Kaynak: RevenueCat/)).toBeInTheDocument()
    expect(within(revenueCat).getByText("Proje bağlamak için panodan RevenueCat'i bağla.")).toBeInTheDocument()
  })

  it('points to the revenue sources when there are no sales yet', async () => {
    dashboardState.revenue = revenueReport({ Proceeds: 0, Daily: [], ByCountry: [], ByProductType: [], RevenueCatByApp: {} })
    render()

    expect(await screen.findByRole('link', { name: 'Gelir kaynaklarını aç' })).toHaveAttribute('href', '/dashboard#revenue-sources')
  })

  it('links the app to a RevenueCat project', async () => {
    dashboardState.sources = revenueSources({ RevenueCat: CONNECTED })
    dashboardState.projects = [{ Id: 'proj1a2b3c', Name: 'Pusula', AppId: null, SyncedDate: null, SyncError: null }]
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'RevenueCat projesi' }))
    await user.click(await screen.findByRole('option', { name: 'Pusula' }))

    await waitFor(() =>
      expect(lastRequestTo('/dashboard/revenuecat/project')?.body).toEqual({ OrganizationId: 7, AppId: 101, ProjectId: 'proj1a2b3c' }),
    )
    expect(await screen.findByText('RevenueCat projesi bağlandı.')).toBeInTheDocument()
  })

  it('leaves the project link to editors', async () => {
    testState.organizations = [organization({ Role: OrgRole.Viewer })]
    dashboardState.sources = revenueSources({ RevenueCat: CONNECTED })
    render()

    expect(await screen.findByRole('button', { name: 'RevenueCat projesi' })).toBeDisabled()
    expect(screen.getByText('Bağlamak için Editör veya üstü rol gerekir.')).toBeInTheDocument()
  })
})
