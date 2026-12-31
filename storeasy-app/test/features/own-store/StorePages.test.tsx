import { fireEvent, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { StorefrontVisibility } from '@/features/own-store/types'
import { endpoint, errorResponse } from '../../support/handlers'
import { ownStoreState, setupOwnStoreApi, storefrontPageApp } from '../../support/ownStore'
import { renderApp } from '../../support/render'
import { server } from '../../support/server'
import { lastRequestTo, requestsTo } from '../../support/state'

setupOwnStoreApi()

const PIXEL = 'Mozilla/5.0 (Linux; Android 15; Pixel 9) AppleWebKit/537.36 Chrome/140.0 Mobile Safari/537.36'
const IPHONE = 'Mozilla/5.0 (iPhone; CPU iPhone OS 19_0 like Mac OS X) AppleWebKit/605.1.15 Version/19.0 Mobile Safari/604.1'

function device(userAgent: string) {
  vi.spyOn(window.navigator, 'userAgent', 'get').mockReturnValue(userAgent)
}

afterEach(() => vi.restoreAllMocks())

describe('the store page', () => {
  it('shows the apps to a visitor without an account', async () => {
    await renderApp({ route: '/store/kuzey-lab', authed: false })

    expect(await screen.findByRole('heading', { name: 'Kuzey Lab', level: 1 })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Rota Saha' })).toHaveAttribute('href', '/store/kuzey-lab/rota-saha')
    expect(screen.getByText('2.1.0 · 30 MB · Android 8.0 ve üstü')).toBeInTheDocument()
    expect(lastRequestTo('/storepages')?.query).toEqual({ Store: 'kuzey-lab' })
    expect(document.title).toBe('Kuzey Lab')
  })

  it('offers to sign in and come back when there is nothing to show', async () => {
    ownStoreState.page = null
    await renderApp({ route: '/store/kuzey-lab', authed: false })

    expect(await screen.findByRole('heading', { name: 'Burada gösterilecek bir şey yok' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Üye olarak giriş yap' })).toHaveAttribute('href', '/login?returnUrl=%2Fstore%2Fkuzey-lab')
  })
})

describe('the page of an app', () => {
  it('downloads on an Android phone and says what comes next', async () => {
    device(PIXEL)
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined)
    const { user } = await renderApp({ route: '/store/kuzey-lab/rota-saha?key=abc', authed: false })

    await user.click(await screen.findByRole('button', { name: /Rota Saha.*indir/i }))
    expect(await screen.findByText('İndirme başladı')).toBeInTheDocument()
    expect(click).toHaveBeenCalledTimes(1)
    expect(lastRequestTo('/storepages/app')?.query).toEqual({ Store: 'kuzey-lab', App: 'rota-saha', Key: 'abc' })
    expect(lastRequestTo('/storepages/download')?.body).toEqual({ Store: 'kuzey-lab', App: 'rota-saha', Key: 'abc' })
    expect(screen.queryByRole('img', { name: /QR/ })).not.toBeInTheDocument()
  })

  it('says why a download did not start', async () => {
    device(PIXEL)
    server.use(endpoint('post', '/storepages/download', () => errorResponse('StorefrontAppNotFound', 'Uygulama bulunamadı.', 404)))
    const { user } = await renderApp({ route: '/store/kuzey-lab/rota-saha', authed: false })

    await user.click(await screen.findByRole('button', { name: /Rota Saha.*indir/i }))
    expect(await screen.findByText('Uygulama bulunamadı.')).toBeInTheDocument()
  })

  it('tells an iPhone that it cannot install the app, without a download', async () => {
    device(IPHONE)
    await renderApp({ route: '/store/kuzey-lab/rota-saha', authed: false })

    expect(await screen.findByRole('heading', { name: 'Rota Saha', level: 1 })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /indir/i })).not.toBeInTheDocument()
    expect(screen.getByText(/iPhone/)).toBeInTheDocument()
  })

  it('shows a code to scan on a computer, and the details under their titles', async () => {
    await renderApp({ route: '/store/kuzey-lab/rota-saha', authed: false })

    expect(await screen.findByRole('heading', { name: 'Telefonuna kur' })).toBeInTheDocument()
    const details = screen.getByText('Güvenlik ayrıntıları').closest('details') as HTMLDetailsElement
    expect(details.open).toBe(false)
    fireEvent.click(screen.getByText('Güvenlik ayrıntıları'))
    expect(screen.getByText('com.example.rota')).toBeInTheDocument()
    expect(document.title).toContain('Rota Saha')
  })

  it('does not link to a list the visitor may not open', async () => {
    ownStoreState.pageApp = storefrontPageApp({ IsStoreListed: false, Visibility: StorefrontVisibility.Link })
    await renderApp({ route: '/store/kuzey-lab/rota-saha?key=abc', authed: false })

    expect(await screen.findByRole('heading', { name: 'Rota Saha', level: 1 })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Kuzey Lab' })).not.toBeInTheDocument()
  })

  it('asks again as a member after the session is known', async () => {
    await renderApp({ route: '/store/kuzey-lab/rota-saha' })

    await screen.findByRole('heading', { name: 'Rota Saha', level: 1 })
    await waitFor(() => expect(requestsTo('/storepages/app')).toHaveLength(1))
    expect(lastRequestTo('/storepages/app')?.headers.authorization).toMatch(/^Bearer /)
  })
})
