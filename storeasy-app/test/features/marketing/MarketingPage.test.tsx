import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { OrgRole } from '@/lib/api/types'
import { MarketingPage } from '@/features/marketing/MarketingPage'
import { formatDuration, metricsOf, parseProjectParam, projectParam, siteHost } from '@/features/marketing/labels'
import { organization } from '../../support/factories'
import { renderWithProviders } from '../../support/render'
import { lastRequestTo, requestsTo, testState } from '../../support/state'
import { marketingDetail, marketingFigures, marketingState, rota, setupMarketingApi } from '../../support/marketing'

setupMarketingApi()

function render(route = '/marketing') {
  return renderWithProviders(<MarketingPage />, { route, path: '/marketing' })
}

function row(name: string) {
  return screen.getByRole('link', { name: `${name} ayrıntılarını aç` }).closest('tr') as HTMLElement
}

describe('MarketingPage', () => {
  it('shows the four figures of the last 30 days with their change', async () => {
    render()

    const board = await screen.findByRole('group', { name: 'Grafikteki sayı' })
    expect(within(board).getByRole('button', { name: 'Site ziyareti: 1.500' })).toHaveAttribute('aria-pressed', 'true')
    expect(within(board).getByRole('button', { name: 'Google tıklaması: 340' })).toBeInTheDocument()
    expect(within(board).getByRole('button', { name: 'Uygulama indirmesi: 410' })).toBeInTheDocument()
    expect(within(board).getByRole('button', { name: 'Gelir (net): $2.100,00' })).toBeInTheDocument()
    expect(within(board).getByText('önce: 1.250')).toBeInTheDocument()
    expect(screen.getByText(/Google aramaları .* gününe kadar/)).toBeInTheDocument()
    expect(lastRequestTo('/marketing/overview')?.query).toMatchObject({ OrganizationId: '7', Days: '30' })
  })

  it('draws the picked figure', async () => {
    const { user } = render()

    expect(await screen.findByRole('img', { name: /Güne göre Site ziyareti/ })).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Uygulama indirmesi: 410' }))
    expect(screen.getByRole('img', { name: /Güne göre Uygulama indirmesi/ })).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Google tıklaması: 340' }))
    expect(screen.getByText('Bu dönemde bu sayı için veri yok.')).toBeInTheDocument()
  })

  it('puts every project side by side, a missing source as a dash and not as zero', async () => {
    render()

    await screen.findByRole('link', { name: 'Pusula ayrıntılarını aç' })
    expect(within(row('Pusula')).getByText('1.200')).toBeInTheDocument()
    expect(within(row('Pusula')).getByText('pusula.example')).toBeInTheDocument()
    expect(within(row('Mola')).getAllByText('-')).toHaveLength(3)
    expect(within(row('Mola')).getByText('90')).toBeInTheDocument()
    expect(within(row('Studio blog')).getByText('300')).toBeInTheDocument()
  })

  it('explains a figure on its info sign without picking it', async () => {
    const { user } = render()

    const info = await screen.findByRole('button', { name: /^Uygulamalarının mağazalardan ilk indirmeleri/ })
    await user.hover(info)
    expect(screen.getByRole('tooltip')).toHaveTextContent('Uygulamalarının mağazalardan ilk indirmeleri')
    await user.click(info)
    expect(screen.getByRole('button', { name: 'Site ziyareti: 1.500' })).toHaveAttribute('aria-pressed', 'true')
  })

  it('asks for the picked period', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: '7 gün' }))
    await waitFor(() => expect(lastRequestTo('/marketing/overview')?.query).toMatchObject({ Days: '7' }))
  })

  it('opens the details of a project with its visit sources and searches', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('link', { name: 'Pusula ayrıntılarını aç' }))
    const drawer = await screen.findByRole('dialog', { name: 'Pusula' })
    const site = await within(drawer).findByRole('article', { name: 'Pusula site' })
    expect(lastRequestTo('/marketing/project')?.query).toMatchObject({ OrganizationId: '7', AppId: '101', Days: '30' })
    expect(within(site).getByText('1:23')).toBeInTheDocument()
    expect(within(site).getByText('%46')).toBeInTheDocument()
    expect(within(within(site).getByRole('table', { name: 'Ziyaret kaynakları' })).getByText('Doğrudan')).toBeInTheDocument()
    expect(within(within(site).getByRole('table', { name: 'Google aramaları' })).getByText('offline map app')).toBeInTheDocument()
    expect(within(site).getByRole('link', { name: "Pusula site sitesini OpenPanel'de aç" })).toHaveAttribute(
      'href',
      'https://stats.example.com/studio/pusula-site',
    )
    await user.click(within(drawer).getByRole('button', { name: 'Kapat' }))
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  })

  it('opens the details from the address, of a site without an app too', async () => {
    render('/marketing?project=site-12')

    expect(await screen.findByRole('dialog')).toBeInTheDocument()
    await waitFor(() => expect(lastRequestTo('/marketing/project')?.query).toMatchObject({ SiteId: '12' }))
  })

  it('connects OpenPanel from the empty state, after the refused secret is corrected', async () => {
    marketingState.overview = {
      ...marketingState.overview,
      HasConnection: false,
      SearchThrough: null,
      Totals: marketingFigures({ Downloads: marketingState.overview.Totals.Downloads }),
    }
    marketingState.sources = { Connection: null, Sites: [] }
    const { user } = render()

    expect(await screen.findByText('Henüz okunan site yok')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Uygulama indirmesi: 410' })).toHaveAttribute('aria-pressed', 'true')
    expect(screen.queryByRole('button', { name: 'Şimdi oku' })).not.toBeInTheDocument()
    await user.click(screen.getAllByRole('button', { name: "OpenPanel'i bağla" })[0])
    const form = screen.getByRole('dialog', { name: 'OpenPanel bağlantısı' })
    await user.click(within(form).getByRole('button', { name: 'Denetle ve kaydet' }))
    expect(within(form).getAllByText('Bu alanı doldur.')).toHaveLength(3)
    await waitFor(() => expect(within(form).getByLabelText('API adresi')).toHaveFocus())
    expect(requestsTo('/marketing/openpanel/connection')).toHaveLength(0)

    await user.type(within(form).getByLabelText('API adresi'), 'https://stats.example.com/api')
    await user.type(within(form).getByLabelText('İstemci kimliği (client ID)'), 'root-client')
    await user.type(within(form).getByLabelText('Gizli anahtar (client secret)'), 'wrong')
    await user.click(within(form).getByRole('button', { name: 'Denetle ve kaydet' }))
    expect(await within(form).findByRole('alert')).toHaveTextContent('OpenPanel bu istemciyi kabul etmedi.')
    await user.clear(within(form).getByLabelText('Gizli anahtar (client secret)'))
    await user.type(within(form).getByLabelText('Gizli anahtar (client secret)'), 'right')
    await user.click(within(form).getByRole('button', { name: 'Denetle ve kaydet' }))

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(lastRequestTo('/marketing/openpanel/connection')?.body).toMatchObject({
      OrganizationId: 7,
      BaseUrl: 'https://stats.example.com/api',
      ClientId: 'root-client',
      ClientSecret: 'right',
      FollowProjects: true,
    })
    expect(await screen.findByRole('button', { name: 'Şimdi oku' })).toBeInTheDocument()
  })

  it('keeps the saved secret only while the address and the client stay', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'OpenPanel bağlantısını değiştir' }))
    const form = screen.getByRole('dialog', { name: 'OpenPanel bağlantısı' })
    expect(within(form).getByPlaceholderText('Kayıtlı anahtar kalsın istersen boş bırak')).toBeInTheDocument()
    await user.type(within(form).getByLabelText('İstemci kimliği (client ID)'), '-2')
    await user.click(within(form).getByRole('button', { name: 'Denetle ve kaydet' }))
    expect(within(form).getAllByText('Bu alanı doldur.')).toHaveLength(1)
    expect(requestsTo('/marketing/openpanel/connection')).toHaveLength(0)
  })

  it('adds a site for an app, filled in from its OpenPanel project', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Mola için site ekle' }))
    const form = screen.getByRole('dialog', { name: 'Site ekle' })
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument()
    await waitFor(() => expect(within(form).getByRole('button', { name: 'OpenPanel projesi' })).toBeEnabled())
    await user.click(within(form).getByRole('button', { name: 'OpenPanel projesi' }))
    expect(screen.queryByRole('option', { name: /Studio blog/ })).not.toBeInTheDocument()
    await user.click(screen.getByRole('option', { name: /Mola web/ }))
    expect(within(form).getByLabelText('Ad')).toHaveValue('Mola web')
    expect(within(form).getByLabelText('Adres')).toHaveValue('https://mola.example')
    await user.click(within(form).getByRole('button', { name: 'Siteyi kaydet' }))

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(lastRequestTo('/marketing/site')?.body).toMatchObject({
      OrganizationId: 7,
      AppId: 103,
      Name: 'Mola web',
      Url: 'https://mola.example',
      ProjectId: 'mola-site',
    })
  })

  it('warns that another project starts the history again', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Pusula site sitesini düzenle' }))
    const form = screen.getByRole('dialog', { name: 'Siteyi düzenle' })
    await user.click(within(form).getByRole('button', { name: 'OpenPanel projesi' }))
    await user.click(await screen.findByRole('option', { name: /Mola web/ }))
    expect(within(form).getByText(/okunan sayılar silinir/)).toBeInTheDocument()
    expect(within(form).getByLabelText('Ad')).toHaveValue('Pusula site')
  })

  it('removes a site after asking', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Studio blog sitesini kaldır' }))
    const dialog = await screen.findByRole('alertdialog')
    expect(requestsTo('/marketing/site')).toHaveLength(0)
    await user.click(within(dialog).getByRole('button', { name: 'Kaldır' }))
    await waitFor(() => expect(lastRequestTo('/marketing/site')?.body).toMatchObject({ OrganizationId: 7, SiteId: 12 }))
    await waitFor(() => expect(screen.queryByRole('button', { name: 'Studio blog sitesini kaldır' })).not.toBeInTheDocument())
  })

  it('shows websites and packages next to the apps, and only the picked kind', async () => {
    marketingState.overview.Projects = [rota(), ...marketingState.overview.Projects]
    const { user } = render()

    await screen.findByRole('link', { name: 'Rota ayrıntılarını aç' })
    expect(within(row('Rota')).getByText('rota.example, 2 paket (npm, NuGet)')).toBeInTheDocument()
    expect(within(row('Rota')).getByText('2.600')).toBeInTheDocument()
    expect(screen.getByRole('columnheader', { name: 'Paket indirmesi' })).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Paketler 1' }))
    expect(screen.getAllByRole('link', { name: /ayrıntılarını aç/ })).toHaveLength(1)
    await user.click(screen.getByRole('button', { name: 'Tümü 4' }))
    expect(screen.getAllByRole('link', { name: /ayrıntılarını aç/ })).toHaveLength(4)
  })

  it('leaves out what a project has no part for: a web product has no revenue tile', async () => {
    marketingState.detail = marketingDetail({
      Project: rota(),
      Sites: [],
      Packages: [
        {
          Package: { Id: 31, Name: 'rota-cli', Registry: 1 },
          Downloads: { Value: 2600, Previous: 2000, Change: 0.3 },
          TotalDownloads: 20480,
        },
      ],
    })
    render('/marketing?project=project-5')

    const drawer = await screen.findByRole('dialog', { name: 'Rota' })
    expect(await within(drawer).findByRole('button', { name: 'Paket indirmesi: 2.600' })).toBeInTheDocument()
    expect(within(drawer).queryByRole('button', { name: /^Gelir/ })).not.toBeInTheDocument()
    expect(within(within(drawer).getByRole('table', { name: 'Paketler' })).getByText('20.480')).toBeInTheDocument()
    expect(lastRequestTo('/marketing/project')?.query).toMatchObject({ ProjectId: '5' })
  })

  it('combines the picked parts into a project', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Birleştir' }))
    const form = screen.getByRole('dialog', { name: 'Tek projede birleştir' })
    expect(await within(form).findByText('rota.example · şu an Rota içinde')).toBeInTheDocument()
    await user.click(within(form).getByRole('button', { name: 'Projeyi kaydet' }))
    expect(within(form).getByRole('alert')).toHaveTextContent('En az bir uygulama, site veya paket seç.')
    expect(requestsTo('/marketing/project')).toHaveLength(0)

    await user.click(within(form).getByRole('checkbox', { name: /^Mola/ }))
    await user.click(within(form).getByRole('checkbox', { name: /^Studio blog/ }))
    expect(within(form).getByLabelText('Proje adı')).toHaveValue('Mola')
    expect(within(form).getByText('2 seçili')).toBeInTheDocument()
    await user.clear(within(form).getByLabelText('Proje adı'))
    await user.type(within(form).getByLabelText('Proje adı'), 'Taken')
    await user.click(within(form).getByRole('button', { name: 'Projeyi kaydet' }))
    expect(await within(form).findByText('Bu adda bir proje zaten var.')).toBeInTheDocument()
    await user.type(within(form).getByLabelText('Proje adı'), ' 2')
    await user.click(within(form).getByRole('button', { name: 'Projeyi kaydet' }))

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(lastRequestTo('/marketing/project')?.body).toEqual({
      OrganizationId: 7,
      Name: 'Taken 2',
      Parts: [
        { Kind: 1, Id: 103 },
        { Kind: 2, Id: 12 },
      ],
    })
  })

  it('edits a project from its details with its parts ticked', async () => {
    marketingState.detail = marketingDetail({ Project: rota(), Sites: [] })
    const { user } = render('/marketing?project=project-5')

    await user.click(await screen.findByRole('button', { name: 'Projeyi düzenle' }))
    const form = await screen.findByRole('dialog', { name: 'Projeyi düzenle' })
    expect(await within(form).findByRole('checkbox', { name: /^Rota web/ })).toBeChecked()
    expect(within(form).getByRole('checkbox', { name: /^Mola/ })).not.toBeChecked()
    await user.click(within(form).getByRole('checkbox', { name: /^Rota web/ }))
    await user.click(within(form).getByRole('button', { name: 'Projeyi kaydet' }))
    await waitFor(() =>
      expect(lastRequestTo('/marketing/project')?.body).toEqual({
        OrganizationId: 7,
        ProjectId: 5,
        Name: 'Rota',
        Parts: [{ Kind: 4, Id: 31 }],
      }),
    )
  })

  it('starts a project with the row it was opened from', async () => {
    const { user } = render('/marketing?project=app-101')

    await user.click(await screen.findByRole('button', { name: 'Başkalarıyla birleştir' }))
    const form = await screen.findByRole('dialog', { name: 'Tek projede birleştir' })
    expect(within(form).getByLabelText('Proje adı')).toHaveValue('Pusula')
    expect(await within(form).findByRole('checkbox', { name: /^Pusula/ })).toBeChecked()
  })

  it('takes a project apart after asking', async () => {
    marketingState.detail = marketingDetail({ Project: rota(), Sites: [] })
    const { user } = render('/marketing?project=project-5')

    await user.click(await screen.findByRole('button', { name: 'Dağıt' }))
    const dialog = await screen.findByRole('alertdialog')
    expect(within(dialog).getByText('Rota dağıtılsın mı?')).toBeInTheDocument()
    await user.click(within(dialog).getByRole('button', { name: 'Dağıt' }))
    await waitFor(() => expect(lastRequestTo('/marketing/project')?.body).toEqual({ OrganizationId: 7, ProjectId: 5 }))
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  })

  it('starts a read', async () => {
    const { user } = render()

    await user.click(await screen.findByRole('button', { name: 'Şimdi oku' }))
    await waitFor(() => expect(lastRequestTo('/marketing/sync')?.body).toMatchObject({ OrganizationId: 7 }))
    expect(await screen.findByText(/Siteler OpenPanel üzerinden okunuyor/)).toBeInTheDocument()
  })

  it('shows a viewer the numbers and no action', async () => {
    testState.organizations = [organization({ Role: OrgRole.Viewer })]
    render()

    expect(await screen.findByRole('button', { name: 'Şimdi oku' })).toBeDisabled()
    await screen.findByRole('listitem', { name: 'Pusula site' })
    expect(screen.queryByRole('button', { name: 'Site ekle' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'OpenPanel bağlantısını değiştir' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Pusula site sitesini kaldır' })).not.toBeInTheDocument()
  })
})

describe('marketing labels', () => {
  it('writes a project into the address and reads it back', () => {
    for (const kind of ['project', 'app', 'site', 'group', 'package'] as const) {
      expect(parseProjectParam(projectParam({ Kind: kind, Id: 12 }))).toEqual({ Kind: kind, Id: 12 })
    }
    expect(parseProjectParam('app-')).toBeNull()
    expect(parseProjectParam(null)).toBeNull()
  })

  it('asks a website for no store figure and a package for no visits', () => {
    expect(metricsOf(rota())).toEqual(['Visits', 'SearchClicks', 'PackageDownloads'])
    expect(metricsOf({ Apps: [], Sites: [], Packages: rota().Packages })).toEqual(['PackageDownloads'])
  })

  it('writes a visit length and an address as people read them', () => {
    expect(formatDuration(83.4)).toBe('1:23')
    expect(formatDuration(5)).toBe('0:05')
    expect(siteHost('https://mola.example/tr/')).toBe('mola.example/tr')
  })
})
