import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderApp } from '../../support/render'
import { setupDashboardApi } from '../../support/dashboard'

setupDashboardApi()

describe('dashboard route', () => {
  it('opens the dashboard as the home screen, first in the menu', async () => {
    await renderApp({ route: '/' })

    await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/dashboard'))
    expect(await screen.findByRole('heading', { name: 'Pano' })).toBeInTheDocument()
    const menu = screen.getAllByRole('navigation')[0]
    const links = within(menu).getAllByRole('link')
    const first = links.find((link) => link.getAttribute('href') === '/dashboard' || link.getAttribute('href') === '/apps')
    expect(first).toHaveAttribute('href', '/dashboard')
    expect(first).toHaveTextContent('Pano')
  })
})
