import { screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderApp } from '../../support/render'
import { setupMarketingApi } from '../../support/marketing'

setupMarketingApi()

describe('marketing route', () => {
  it('opens from its own menu item', async () => {
    await renderApp({ route: '/marketing' })

    expect(await screen.findByRole('heading', { name: 'Pazarlama', level: 1 })).toBeInTheDocument()
    const menu = screen.getAllByRole('navigation')[0]
    expect(within(menu).getByRole('link', { name: 'Pazarlama' })).toHaveAttribute('href', '/marketing')
  })
})
