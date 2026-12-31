import { http, HttpResponse, type HttpHandler } from 'msw'

// The dev mock's own store (OwnStoreController and StorePagesController): a store with a few sample apps, kept in memory
// until the page is reloaded. Nothing is uploaded or downloaded for real.

const BASE = '*/api/v1.0'

function envelope<T>(data: T) {
  return HttpResponse.json({ isSuccess: true, statusCode: 200, messages: [], data })
}

function refuse(key: string, message: string, status: number) {
  return HttpResponse.json({ isSuccess: false, statusCode: status, messages: [{ key, message, type: 3 }], data: null }, { status })
}

const daysAgo = (days: number) => new Date(Date.now() - days * 86_400_000).toISOString()

const SIGNER = '8f3c1f0a5b7e42d9a6c4e1907b2d5f8813ac6e4f9b0d7c2a5e8f1b3d6c9a0e4f'

function screenshot(from: string, to: string, title: string): string {
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="540" height="1080"><defs><linearGradient id="g" x2="0" y2="1"><stop stop-color="${from}"/><stop offset="1" stop-color="${to}"/></linearGradient></defs><rect width="540" height="1080" fill="url(#g)"/><text x="40" y="140" font-family="sans-serif" font-size="54" font-weight="700" fill="#fff">${title}</text><g fill="#fff" fill-opacity=".18"><rect x="40" y="220" width="460" height="220" rx="28"/><rect x="40" y="470" width="460" height="120" rx="28"/><rect x="40" y="620" width="460" height="120" rx="28"/></g></svg>`
  return `data:image/svg+xml,${encodeURIComponent(svg)}`
}

interface MockRelease {
  Id: number
  SessionId: number
  VersionName: string
  VersionCode: number
  MinSdk: number
  Size: number
  Sha256: string
  Signer: string
  Notes: string | null
  PublishedDate: string
  PublishedByUserName: string
  Downloads: number
}

interface MockApp {
  Id: number
  AppId: number
  Name: string
  Slug: string
  Visibility: number
  ShareKey: string
  Summary: string | null
  Description: string | null
  IconUrl: string | null
  HasOwnIcon: boolean
  Screenshots: Array<{ AssetId: number; Url: string }>
  PackageName: string | null
  CurrentId: number | null
  RecentDownloads: number
  Releases: MockRelease[]
  Packages: Array<{
    SessionId: number
    FileName: string
    Size: number
    PackageName: string
    VersionName: string
    VersionCode: string
    UploadedDate: string
  }>
}

function release(id: number, version: string, code: number, days: number, downloads: number, notes: string | null): MockRelease {
  return {
    Id: id,
    SessionId: 900 + id,
    VersionName: version,
    VersionCode: code,
    MinSdk: 26,
    Size: 31_400_000 + code * 1000,
    Sha256: `b1946ac92492d2347c6235b4d2611184e2a7c5f0d3b8961f4c7ea05d9b3f${String(1000 + code).slice(-4)}`,
    Signer: SIGNER,
    Notes: notes,
    PublishedDate: daysAgo(days),
    PublishedByUserName: 'demo',
    Downloads: downloads,
  }
}

let store: { Slug: string; Title: string; Description: string | null; IsOpen: boolean } | null = {
  Slug: 'kuzey-lab',
  Title: 'Kuzey Lab',
  Description: "Play Store'a koymadığımız uygulamalar ve deneme sürümleri.",
  IsOpen: true,
}

let nextId = 100

let apps: MockApp[] = [
  {
    Id: 1,
    AppId: 8001,
    Name: 'Rota Saha',
    Slug: 'rota-saha',
    Visibility: 1,
    ShareKey: 'demo-key-1',
    Summary: 'Saha ekipleri için günlük rota ve teslim listesi',
    Description:
      'Günün duraklarını sırayla gösterir, çevrimdışı çalışır ve teslimleri tek dokunuşla işaretler.\n\nHarita, bağlantı olmadan da açılır. Gün sonunda liste kendiliğinden eşitlenir.',
    IconUrl: null,
    HasOwnIcon: false,
    Screenshots: [
      { AssetId: 1, Url: screenshot('#4636ff', '#1b1464', 'Bugün') },
      { AssetId: 2, Url: screenshot('#0f766e', '#042f2e', 'Harita') },
      { AssetId: 3, Url: screenshot('#a1430b', '#431407', 'Teslim') },
    ],
    PackageName: 'com.example.rota',
    CurrentId: 12,
    RecentDownloads: 84,
    Releases: [
      release(12, '2.1.0', 21, 2, 61, 'Harita çevrimdışı açılıyor.\nTeslim listesi iki kat hızlı.'),
      release(11, '2.0.0', 20, 31, 148, 'Yeni ana ekran.'),
      release(10, '1.4.2', 14, 74, 203, null),
    ],
    Packages: [
      {
        SessionId: 990,
        FileName: 'rota-saha-2.2.0-release.apk',
        Size: 32_900_000,
        PackageName: 'com.example.rota',
        VersionName: '2.2.0',
        VersionCode: '22',
        UploadedDate: daysAgo(0),
      },
    ],
  },
  {
    Id: 2,
    AppId: 8002,
    Name: 'Kiosk Ekranı',
    Slug: 'kiosk-ekrani',
    Visibility: 2,
    ShareKey: 'demo-key-2',
    Summary: 'Tableti tek uygulamaya kilitleyen vitrin ekranı',
    Description: null,
    IconUrl: null,
    HasOwnIcon: false,
    Screenshots: [],
    PackageName: 'com.example.kiosk',
    CurrentId: 20,
    RecentDownloads: 6,
    Releases: [release(20, '0.9.4', 9, 12, 17, 'İlk deneme sürümü.')],
    Packages: [],
  },
  {
    Id: 3,
    AppId: 8003,
    Name: 'Depo Sayım',
    Slug: 'depo-sayim',
    Visibility: 3,
    ShareKey: 'demo-key-3',
    Summary: null,
    Description: null,
    IconUrl: null,
    HasOwnIcon: false,
    Screenshots: [],
    PackageName: null,
    CurrentId: null,
    RecentDownloads: 0,
    Releases: [],
    Packages: [],
  },
]

const origin = () => window.location.origin
const current = (app: MockApp) => app.Releases.find((item) => item.Id === app.CurrentId) ?? null
const releaseDto = (app: MockApp, item: MockRelease) => ({ ...item, IsCurrent: item.Id === app.CurrentId })
const storeDto = () => (store ? { ...store, Url: `${origin()}/store/${store.Slug}` } : null)

function appDto(app: MockApp) {
  const { Releases: releases, Packages: packages, ...rest } = app
  const now = current(app)
  return {
    ...rest,
    ShareKey: app.Visibility === 2 ? app.ShareKey : null,
    Url: `${origin()}/store/${store?.Slug}/${app.Slug}${app.Visibility === 2 ? `?key=${app.ShareKey}` : ''}`,
    Current: now ? releaseDto(app, now) : null,
    Downloads: releases.reduce((sum, item) => sum + item.Downloads, 0),
    Waiting: packages[0] ?? null,
  }
}

function pageApp(app: MockApp) {
  const now = current(app) as MockRelease
  return {
    Slug: app.Slug,
    Name: app.Name,
    Summary: app.Summary,
    IconUrl: app.IconUrl,
    Visibility: app.Visibility,
    VersionName: now.VersionName,
    MinSdk: now.MinSdk,
    Size: now.Size,
    PublishedDate: now.PublishedDate,
  }
}

const notFound = () => refuse('StorefrontAppNotFound', 'App not found in the store.', 404)

export const ownStoreMockHandlers: HttpHandler[] = [
  http.get(`${BASE}/ownstore`, () =>
    envelope({ Store: storeDto(), CanCreate: true, SuggestedSlug: 'kuzey-lab', Apps: store ? apps.map(appDto) : [] }),
  ),
  http.put(`${BASE}/ownstore`, async ({ request }) => {
    const body = (await request.json()) as { Slug: string; Title: string; Description?: string; IsOpen: boolean }
    store = { Slug: body.Slug, Title: body.Title, Description: body.Description || null, IsOpen: body.IsOpen }
    return envelope(storeDto())
  }),
  http.get(`${BASE}/ownstore/app`, ({ request }) => {
    const id = Number(new URL(request.url).searchParams.get('StorefrontAppId'))
    const app = apps.find((item) => item.Id === id)
    return app
      ? envelope({ App: appDto(app), Releases: app.Releases.map((item) => releaseDto(app, item)), Packages: app.Packages })
      : notFound()
  }),
  http.put(`${BASE}/ownstore/app`, async ({ request }) => {
    const body = (await request.json()) as {
      StorefrontAppId?: number
      AppId?: number
      Name: string
      Summary?: string
      Description?: string
      Visibility: number
    }
    const existing = apps.find((item) => item.Id === body.StorefrontAppId)
    const id = existing?.Id ?? nextId++
    const app: MockApp = {
      ...(existing ?? {
        Id: id,
        AppId: body.AppId ?? 9000 + id,
        Slug: `app-${id}`,
        ShareKey: `demo-key-${id}`,
        IconUrl: null,
        HasOwnIcon: false,
        Screenshots: [],
        PackageName: null,
        CurrentId: null,
        RecentDownloads: 0,
        Releases: [],
        Packages: [],
      }),
      Name: body.Name,
      Summary: body.Summary || null,
      Description: body.Description || null,
      Visibility: body.Visibility,
    }
    apps = existing ? apps.map((item) => (item === existing ? app : item)) : [...apps, app]
    return envelope(appDto(app))
  }),
  http.delete(`${BASE}/ownstore/app`, async ({ request }) => {
    const body = (await request.json()) as { StorefrontAppId: number }
    apps = apps.filter((item) => item.Id !== body.StorefrontAppId)
    return envelope(body.StorefrontAppId)
  }),
  http.post(`${BASE}/ownstore/app/link`, async ({ request }) => {
    const body = (await request.json()) as { StorefrontAppId: number }
    const app = apps.find((item) => item.Id === body.StorefrontAppId)
    if (!app) {
      return notFound()
    }
    app.ShareKey = `demo-key-${nextId++}`
    return envelope(appDto(app))
  }),
  http.post(`${BASE}/ownstore/release`, async ({ request }) => {
    const body = (await request.json()) as { StorefrontAppId: number; SessionId: number; Notes?: string }
    const app = apps.find((item) => item.Id === body.StorefrontAppId)
    const item = app?.Packages.find((candidate) => candidate.SessionId === body.SessionId)
    if (!app || !item) {
      return refuse('StorefrontPackageNotReady', 'This package is not ready to publish.', 409)
    }
    const added: MockRelease = {
      ...release(nextId++, item.VersionName, Number(item.VersionCode), 0, 0, body.Notes || null),
      SessionId: item.SessionId,
      Size: item.Size,
    }
    app.Releases = [added, ...app.Releases]
    app.Packages = app.Packages.filter((candidate) => candidate !== item)
    app.CurrentId = added.Id
    app.PackageName = item.PackageName
    return envelope(releaseDto(app, added))
  }),
  http.put(`${BASE}/ownstore/release`, async ({ request }) => {
    const body = (await request.json()) as { ReleaseId: number; Notes?: string; MakeCurrent: boolean }
    const app = apps.find((item) => item.Releases.some((candidate) => candidate.Id === body.ReleaseId))
    const item = app?.Releases.find((candidate) => candidate.Id === body.ReleaseId)
    if (!app || !item) {
      return refuse('StorefrontReleaseNotFound', 'Version not found.', 404)
    }
    item.Notes = body.Notes === undefined ? item.Notes : body.Notes || null
    app.CurrentId = body.MakeCurrent ? item.Id : app.CurrentId
    return envelope(releaseDto(app, item))
  }),
  http.delete(`${BASE}/ownstore/release`, async ({ request }) => {
    const body = (await request.json()) as { ReleaseId: number }
    apps = apps.map((app) => ({
      ...app,
      Releases: app.Releases.filter((item) => item.Id !== body.ReleaseId),
      CurrentId: app.CurrentId === body.ReleaseId ? null : app.CurrentId,
    }))
    return envelope(body.ReleaseId)
  }),
  http.get(`${BASE}/storepages`, ({ request }) =>
    store && new URL(request.url).searchParams.get('Store') === store.Slug
      ? envelope({
          Title: store.Title,
          Description: store.Description,
          LogoUrl: null,
          IsOpen: store.IsOpen,
          IsMember: true,
          Apps: apps.filter((app) => app.Visibility !== 2 && current(app)).map(pageApp),
        })
      : refuse('StorefrontNotFound', 'Store not found.', 404),
  ),
  http.get(`${BASE}/storepages/app`, ({ request }) => {
    const app = apps.find((item) => item.Slug === new URL(request.url).searchParams.get('App') && current(item))
    if (!app || !store) {
      return notFound()
    }
    const now = current(app) as MockRelease
    return envelope({
      ...pageApp(app),
      StoreTitle: store.Title,
      StoreLogoUrl: null,
      IsStoreListed: true,
      IsMember: true,
      Description: app.Description,
      Screenshots: app.Screenshots.map((item) => item.Url),
      PackageName: app.PackageName,
      VersionCode: now.VersionCode,
      Sha256: now.Sha256,
      Signer: now.Signer,
      Releases: app.Releases.filter((item) => item.VersionCode <= now.VersionCode).map((item) => ({
        VersionName: item.VersionName,
        Notes: item.Notes,
        PublishedDate: item.PublishedDate,
      })),
    })
  }),
  http.post(`${BASE}/storepages/download`, async ({ request }) => {
    const body = (await request.json()) as { App: string }
    const app = apps.find((item) => item.Slug === body.App && current(item))
    if (!app) {
      return notFound()
    }
    const now = current(app) as MockRelease
    return envelope({ Url: 'data:text/plain,demo', FileName: `${app.Slug}-${now.VersionName}.apk`, Size: now.Size, Sha256: now.Sha256 })
  }),
]
