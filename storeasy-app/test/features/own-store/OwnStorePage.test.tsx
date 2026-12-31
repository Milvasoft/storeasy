import { screen, waitFor, within } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { beforeEach, describe, expect, it } from 'vitest'
import { OwnStorePage } from '@/features/own-store/OwnStorePage'
import { ArtifactSessionStatus } from '@/features/intake/types'
import { StorefrontVisibility } from '@/features/own-store/types'
import { OrgRole } from '@/lib/api/types'
import { organization } from '../../support/factories'
import { endpoint, errorResponse } from '../../support/handlers'
import { ownStoreState, setupOwnStoreApi, storefrontApp, storefrontPackage } from '../../support/ownStore'
import { PART_URL, phase3State, sessionDetail, setupPhase3Api } from '../../support/phase3'
import { renderApp, renderWithProviders } from '../../support/render'
import { server } from '../../support/server'
import { lastRequestTo, requestsTo, testState } from '../../support/state'

setupPhase3Api()
setupOwnStoreApi()

// The bucket the parts of an uploaded APK go to.
beforeEach(() =>
  server.use(
    http.put(
      PART_URL,
      () => new HttpResponse(null, { status: 200, headers: { ETag: '"etag-1"', 'Access-Control-Expose-Headers': 'ETag' } }),
    ),
  ),
)

function render(route = '/own-store') {
  return renderWithProviders(<OwnStorePage />, { route, path: '/own-store' })
}

const drawer = (name: string) => screen.findByRole('dialog', { name })

describe('OwnStorePage', () => {
  it('opens from its own menu item', async () => {
    await renderApp({ route: '/own-store' })

    expect(await screen.findByRole('heading', { name: 'Mağazam', level: 1 })).toBeInTheDocument()
    expect(within(screen.getAllByRole('navigation')[0]).getByRole('link', { name: 'Mağazam' })).toHaveAttribute('href', '/own-store')
  })

  it('offers to create the store, with the suggested address', async () => {
    ownStoreState.overview = { Store: null, CanCreate: true, SuggestedSlug: 'kuzey-lab', Apps: [] }
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Mağazayı oluştur' }))
    const form = await drawer('Mağazayı oluştur')
    const address = within(form).getByRole('textbox', { name: /^Adres/ })
    expect(address).toHaveValue('kuzey-lab')
    await user.clear(address)
    await user.type(address, 'kuzey--lab')
    await user.click(within(form).getByRole('button', { name: 'Mağazayı oluştur' }))
    expect(within(form).getByText(/3 ile 40 karakter arası/)).toBeInTheDocument()
    expect(requestsTo('/ownstore').some((request) => request.method === 'PUT')).toBe(false)

    await user.clear(address)
    await user.type(address, 'kuzey')
    await user.click(within(form).getByRole('button', { name: 'Mağazayı oluştur' }))
    await waitFor(() =>
      expect(requestsTo('/ownstore').find((request) => request.method === 'PUT')?.body).toMatchObject({
        OrganizationId: 7,
        Slug: 'kuzey',
        IsOpen: true,
      }),
    )
    expect(await screen.findByText('Mağazada henüz uygulama yok')).toBeInTheDocument()
  })

  it('says who can create the store when this member or installation cannot', async () => {
    ownStoreState.overview = { Store: null, CanCreate: false, SuggestedSlug: null, Apps: [] }
    render()

    expect(await screen.findByText(/Bu organizasyon için kendi mağazası açık değil/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Mağazayı oluştur' })).not.toBeInTheDocument()
  })

  it('lists the apps with what is offered and what waits', async () => {
    render()

    const item = (await screen.findByRole('link', { name: 'Rota Saha ayrıntılarını aç' })).closest('li') as HTMLElement
    expect(within(item).getByText('Herkes')).toBeInTheDocument()
    expect(within(item).getByText('2.1.0')).toBeInTheDocument()
    expect(within(item).getByText('2.2.0 sürümü yayınlanmaya hazır')).toBeInTheDocument()
    expect(screen.getByText('app.example/store/kuzey-lab')).toBeInTheDocument()
    expect(screen.getByText('412')).toBeInTheDocument()
  })

  it('publishes a waiting package with its notes', async () => {
    const { user } = render('/own-store?app=31')

    await user.click(await screen.findByRole('button', { name: '2.2.0 sürümünü yayınla' }))
    const form = await drawer('2.2.0 sürümünü yayınla')
    await user.type(within(form).getByRole('textbox', { name: /Yenilikler/ }), 'Hızlı açılış')
    await user.click(within(form).getByRole('button', { name: 'Yayınla' }))

    expect(await screen.findByText('2.2.0 sürümü yayında.')).toBeInTheDocument()
    expect(lastRequestTo('/ownstore/release')?.body).toEqual({
      OrganizationId: 7,
      StorefrontAppId: 31,
      SessionId: 903,
      Notes: 'Hızlı açılış',
    })
    await waitFor(() => expect(screen.queryByRole('button', { name: '2.2.0 sürümünü yayınla' })).not.toBeInTheDocument())
  })

  it('keeps the form open with the reason when a package is refused', async () => {
    server.use(
      endpoint('post', '/ownstore/release', () => errorResponse('StorefrontSignerMismatch', 'Bu paketin imzası öncekinden farklı.', 409)),
    )
    const { user } = render('/own-store?app=31')

    await user.click(await screen.findByRole('button', { name: '2.2.0 sürümünü yayınla' }))
    const form = await drawer('2.2.0 sürümünü yayınla')
    await user.click(within(form).getByRole('button', { name: 'Yayınla' }))
    expect(await within(form).findByText('Bu paketin imzası öncekinden farklı.')).toBeInTheDocument()
  })

  it('warns that phones do not go back before offering an older version', async () => {
    const { user } = render('/own-store?app=31')

    await user.click(await screen.findByRole('button', { name: '2.0.0 sürümü için işlemler' }))
    await user.click(await screen.findByRole('menuitem', { name: 'Bu sürümü sun' }))
    const question = await screen.findByRole('alertdialog')
    expect(question).toHaveTextContent('Android, yeni sürümün üstüne eskisini kurmaz')
    await user.click(within(question).getByRole('button', { name: 'Bu sürümü sun' }))
    await waitFor(() =>
      expect(lastRequestTo('/ownstore/release')?.body).toMatchObject({ OrganizationId: 7, ReleaseId: 51, MakeCurrent: true }),
    )
  })

  it('renews only the link of an app shown with its link', async () => {
    const app = storefrontApp({
      Visibility: StorefrontVisibility.Link,
      ShareKey: 'k',
      Url: 'https://app.example/store/kuzey-lab/rota-saha?key=k',
    })
    ownStoreState.detail = { ...ownStoreState.detail, App: app }
    const { user } = render('/own-store?app=31')

    await user.click(await screen.findByRole('button', { name: 'Bağlantıyı yenile' }))
    await user.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Bağlantıyı yenile' }))
    await waitFor(() => expect(lastRequestTo('/ownstore/app/link')?.body).toEqual({ OrganizationId: 7, StorefrontAppId: 31 }))
  })

  it('adds an app that is in no other store', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Uygulama ekle' }))
    const form = await drawer('Uygulama ekle')
    await user.type(within(form).getByRole('textbox', { name: /^Ad/ }), 'Depo Sayım')
    await user.click(within(form).getByRole('radio', { name: /Bağlantısı olanlar/ }))
    await user.click(within(form).getByRole('button', { name: 'Uygulamayı ekle' }))
    await waitFor(() =>
      expect(requestsTo('/ownstore/app').find((request) => request.method === 'PUT')?.body).toMatchObject({
        Name: 'Depo Sayım',
        Visibility: StorefrontVisibility.Link,
      }),
    )
    // Its drawer opens, where the APK is uploaded.
    expect(await drawer('Depo Sayım')).toBeInTheDocument()
  })

  it('uploads an APK held, and lists it once the checks passed', async () => {
    ownStoreState.detail = { ...ownStoreState.detail, Packages: [] }
    phase3State.session = sessionDetail({ Status: ArtifactSessionStatus.Held })
    const { user } = render('/own-store?app=31')

    const panel = await drawer('Rota Saha')
    await within(panel).findByText('Sürümler')
    ownStoreState.detail = {
      ...ownStoreState.detail,
      Packages: [storefrontPackage({ SessionId: phase3State.upload.SessionId, VersionName: '2.3.0' })],
    }
    await user.upload(panel.querySelector('input[type="file"]') as HTMLInputElement, new File(['apk'], 'rota.apk'))
    expect(await screen.findByRole('button', { name: '2.3.0 sürümünü yayınla' }, { timeout: 4000 })).toBeInTheDocument()
    expect(requestsTo('/apps/101/artifacts').at(-1)?.body).toMatchObject({ FileName: 'rota.apk' })
    expect(within(panel).queryByText('Bu paket yayınlanamaz')).not.toBeInTheDocument()
  })

  it('says when an uploaded package cannot be published, with the way to its findings', async () => {
    phase3State.session = sessionDetail({ Status: ArtifactSessionStatus.Rejected })
    const { user } = render('/own-store?app=31')

    const panel = await drawer('Rota Saha')
    await within(panel).findByText('Sürümler')
    await user.upload(panel.querySelector('input[type="file"]') as HTMLInputElement, new File(['apk'], 'rota.apk'))
    expect(await within(panel).findByText('Bu paket yayınlanamaz', undefined, { timeout: 4000 })).toBeInTheDocument()
    expect(within(panel).getByRole('link', { name: 'Bulunanları gör' })).toHaveAttribute(
      'href',
      `/intake/sessions/${phase3State.upload.SessionId}`,
    )
  })

  it('leaves a viewer with reading and sharing only', async () => {
    testState.organizations = [organization({ Role: OrgRole.Viewer })]
    render('/own-store?app=31')

    const panel = await drawer('Rota Saha')
    expect(await within(panel).findByText('Yüklemek için Editör veya üstü rol gerekir.')).toBeInTheDocument()
    expect(within(panel).getByRole('button', { name: 'Rota Saha için QR kodunu göster' })).toBeInTheDocument()
    expect(within(panel).queryByRole('button', { name: 'Sayfayı düzenle' })).not.toBeInTheDocument()
    expect(within(panel).queryByRole('button', { name: '2.2.0 sürümünü yayınla' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Uygulama ekle' })).not.toBeInTheDocument()
  })
})
