import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { StoreKind } from '@/lib/api/types'
import { setupContentApi } from '../../support/content'
import { appDetail, storeRecord } from '../../support/factories'
import { renderApp } from '../../support/render'
import { testState } from '../../support/state'

setupContentApi()

const LISTING = '/apps/101/listing/texts?store=apple'

function menu() {
  return screen.getByRole('navigation', { name: 'Uygulama bölümleri' })
}

const toggle = () => within(menu()).getByRole('button', { name: /^Uygulama bölümleri:/ })

describe('app menu', () => {
  it('groups the sections and leaves out a group with nothing to show', async () => {
    await renderApp({ route: '/apps/101' })
    await screen.findByRole('heading', { name: 'Pusula', level: 1 })

    const names = within(menu())
      .getAllByRole('group')
      .map((group) => group.getAttribute('aria-labelledby'))
      .map((id) => document.getElementById(id ?? '')?.textContent)
    expect(names).toEqual(['Uygulama', 'Mağaza sayfası', 'Yayına hazırlık', 'Sonuçlar', 'Bilgiler'])
    expect(within(menu()).getByRole('link', { name: /^Derlemeler/ })).toHaveAttribute('href', '/apps/101/builds')
    expect(within(menu()).queryByRole('link', { name: 'winget' })).not.toBeInTheDocument()
  })

  it('shows the store sections of the stores the app is in, each link with a store it exists for', async () => {
    testState.appDetail = appDetail({ Stores: [storeRecord(), storeRecord({ StoreAppId: 301, Store: StoreKind.Winget })] })
    await renderApp({ route: LISTING })
    await screen.findByLabelText('Anahtar kelimeler')

    const stores = within(menu()).getByRole('group', { name: 'Mağazalar' })
    expect(within(stores).getByRole('link', { name: 'winget' })).toHaveAttribute('href', '/apps/101/winget?store=winget')
  })

  it('is the same on the section screens, EAS included, and follows its feature switch', async () => {
    const { unmount } = await renderApp({ route: LISTING, flags: { EasBuilds: true } })
    await screen.findByLabelText('Anahtar kelimeler')
    expect(within(menu()).getByRole('link', { name: 'EAS' })).toHaveAttribute('href', '/apps/101/eas')
    unmount()

    await renderApp({ route: LISTING, flags: { EasBuilds: false } })
    await screen.findByLabelText('Anahtar kelimeler')
    expect(within(menu()).queryByRole('link', { name: 'EAS' })).not.toBeInTheDocument()
  })

  it('names a section screen after the section, not the app, with one h1', async () => {
    await renderApp({ route: LISTING })
    await screen.findByLabelText('Anahtar kelimeler')

    const titles = screen.getAllByRole('heading', { level: 1 })
    expect(titles).toHaveLength(1)
    expect(titles[0]).not.toHaveTextContent('Pusula')
  })

  it('opens under its button and closes with Escape and an outside click, giving focus back on Escape', async () => {
    const { user } = await renderApp({ route: LISTING })
    await screen.findByLabelText('Anahtar kelimeler')

    expect(toggle()).toHaveTextContent('Mağaza kaydı · Metinler')
    await user.click(toggle())
    expect(toggle()).toHaveAttribute('aria-expanded', 'true')
    await user.tab()
    expect(within(menu()).getByRole('link', { name: 'Genel bakış' })).toHaveFocus()
    await user.keyboard('{Escape}')
    expect(toggle()).toHaveAttribute('aria-expanded', 'false')
    expect(toggle()).toHaveFocus()

    await user.click(toggle())
    await user.click(screen.getByRole('heading', { level: 1 }))
    expect(toggle()).toHaveAttribute('aria-expanded', 'false')
  })

  it('closes on a choice and gives focus back to its button on the new screen', async () => {
    const { user } = await renderApp({ route: LISTING })
    await screen.findByLabelText('Anahtar kelimeler')

    await user.click(toggle())
    await user.click(within(menu()).getByRole('link', { name: 'İşler' }))

    expect(await screen.findByRole('heading', { name: 'İşler', level: 1 })).toBeInTheDocument()
    expect(toggle()).toHaveAttribute('aria-expanded', 'false')
    await waitFor(() => expect(toggle()).toHaveFocus())
  })
})
