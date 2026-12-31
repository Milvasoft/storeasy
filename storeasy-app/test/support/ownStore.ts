import type { HttpHandler } from 'msw'
import { beforeEach } from 'vitest'
import {
  StorefrontVisibility,
  type StorefrontAppDetailDto,
  type StorefrontAppDto,
  type StorefrontDto,
  type StorefrontOverviewDto,
  type StorefrontPackageDto,
  type StorefrontPageAppDetailDto,
  type StorefrontPageDto,
  type StorefrontReleaseDto,
} from '@/features/own-store/types'
import { endpoint, envelope, errorResponse } from './handlers'
import { server } from './server'

// The own store's fake backend (OwnStoreController and StorePagesController): DTO builders typed with the screens' own
// contract, and one handler per endpoint of src/features/own-store/api.ts (ownStoreContract.test.ts checks the pairing).

const STORE_URL = 'https://app.example/store/kuzey-lab'

export function storefront(overrides: Partial<StorefrontDto> = {}): StorefrontDto {
  return { Slug: 'kuzey-lab', Title: 'Kuzey Lab', Description: 'Deneme sürümleri', IsOpen: true, Url: STORE_URL, ...overrides }
}

export function storefrontRelease(overrides: Partial<StorefrontReleaseDto> = {}): StorefrontReleaseDto {
  return {
    Id: 52,
    SessionId: 902,
    VersionName: '2.1.0',
    VersionCode: 21,
    MinSdk: 26,
    Size: 31_457_280,
    Sha256: 'a'.repeat(64),
    Signer: 'b'.repeat(64),
    Notes: 'Harita çevrimdışı açılıyor.',
    PublishedDate: '2026-12-01T09:00:00Z',
    PublishedByUserName: 'demo',
    IsCurrent: true,
    Downloads: 61,
    ...overrides,
  }
}

const older = () => storefrontRelease({ Id: 51, SessionId: 901, VersionName: '2.0.0', VersionCode: 20, IsCurrent: false, Notes: null })

export function storefrontPackage(overrides: Partial<StorefrontPackageDto> = {}): StorefrontPackageDto {
  return {
    SessionId: 903,
    FileName: 'rota-2.2.0.apk',
    Size: 32_505_856,
    PackageName: 'com.example.rota',
    VersionName: '2.2.0',
    VersionCode: '22',
    UploadedDate: '2026-12-02T09:00:00Z',
    ...overrides,
  }
}

export function storefrontApp(overrides: Partial<StorefrontAppDto> = {}): StorefrontAppDto {
  return {
    Id: 31,
    AppId: 101,
    Name: 'Rota Saha',
    Slug: 'rota-saha',
    Visibility: StorefrontVisibility.Public,
    Url: `${STORE_URL}/rota-saha`,
    ShareKey: null,
    Summary: 'Günlük rota listesi',
    Description: 'Durakları sırayla gösterir.',
    IconUrl: null,
    HasOwnIcon: false,
    Screenshots: [],
    PackageName: 'com.example.rota',
    Current: storefrontRelease(),
    Downloads: 412,
    RecentDownloads: 84,
    Waiting: storefrontPackage(),
    ...overrides,
  }
}

export function storefrontPageApp(overrides: Partial<StorefrontPageAppDetailDto> = {}): StorefrontPageAppDetailDto {
  return {
    Slug: 'rota-saha',
    Name: 'Rota Saha',
    Summary: 'Günlük rota listesi',
    IconUrl: null,
    Visibility: StorefrontVisibility.Public,
    VersionName: '2.1.0',
    MinSdk: 26,
    Size: 31_457_280,
    PublishedDate: '2026-12-01T09:00:00Z',
    StoreTitle: 'Kuzey Lab',
    StoreLogoUrl: null,
    IsStoreListed: true,
    IsMember: false,
    Description: 'Durakları sırayla gösterir.',
    Screenshots: [],
    PackageName: 'com.example.rota',
    VersionCode: 21,
    Sha256: 'a'.repeat(64),
    Signer: 'b'.repeat(64),
    Releases: [
      { VersionName: '2.1.0', Notes: 'Harita çevrimdışı açılıyor.', PublishedDate: '2026-12-01T09:00:00Z' },
      { VersionName: '2.0.0', Notes: null, PublishedDate: '2026-11-01T09:00:00Z' },
    ],
    ...overrides,
  }
}

interface OwnStoreState {
  overview: StorefrontOverviewDto
  detail: StorefrontAppDetailDto
  /** Null answers 404. */
  page: StorefrontPageDto | null
  pageApp: StorefrontPageAppDetailDto | null
}

function initial(): OwnStoreState {
  return {
    overview: { Store: storefront(), CanCreate: true, SuggestedSlug: 'kuzey-lab', Apps: [storefrontApp()] },
    detail: { App: storefrontApp(), Releases: [storefrontRelease(), older()], Packages: [storefrontPackage()] },
    page: {
      Title: 'Kuzey Lab',
      Description: 'Deneme sürümleri',
      LogoUrl: null,
      IsOpen: true,
      IsMember: false,
      Apps: [storefrontPageApp()],
    },
    pageApp: storefrontPageApp(),
  }
}

export const ownStoreState: OwnStoreState = initial()

const json = (data: unknown) => Response.json(envelope(data))

export const ownStoreHandlers: HttpHandler[] = [
  endpoint('get', '/ownstore', () => json(ownStoreState.overview)),
  endpoint('put', '/ownstore', ({ body }) => {
    ownStoreState.overview = { ...ownStoreState.overview, Store: storefront(body as Partial<StorefrontDto>) }
    return json(ownStoreState.overview.Store)
  }),
  endpoint('get', '/ownstore/app', () => json(ownStoreState.detail)),
  endpoint('put', '/ownstore/app', ({ body }) => {
    const { Name, Visibility } = body as { Name: string; Visibility: StorefrontVisibility }
    const app = { ...ownStoreState.detail.App, Name, Visibility }
    ownStoreState.detail = { ...ownStoreState.detail, App: app }
    return json(app)
  }),
  endpoint('delete', '/ownstore/app', () => {
    ownStoreState.overview = { ...ownStoreState.overview, Apps: [] }
    return json(31)
  }),
  endpoint('post', '/ownstore/app/link', () => json(ownStoreState.detail.App)),
  endpoint('post', '/ownstore/release', () => {
    const release = storefrontRelease({ Id: 53, SessionId: 903, VersionName: '2.2.0', VersionCode: 22 })
    ownStoreState.detail = {
      App: storefrontApp({ Current: release, Waiting: null }),
      Releases: [release, ...ownStoreState.detail.Releases.map((item) => ({ ...item, IsCurrent: false }))],
      Packages: [],
    }
    return json(release)
  }),
  endpoint('put', '/ownstore/release', () => json(ownStoreState.detail.Releases[0])),
  endpoint('delete', '/ownstore/release', () => json(51)),
  endpoint('get', '/storepages', () =>
    ownStoreState.page ? json(ownStoreState.page) : errorResponse('StorefrontNotFound', 'Mağaza bulunamadı.', 404),
  ),
  endpoint('get', '/storepages/app', () =>
    ownStoreState.pageApp ? json(ownStoreState.pageApp) : errorResponse('StorefrontAppNotFound', 'Uygulama bulunamadı.', 404),
  ),
  endpoint('post', '/storepages/download', () =>
    json({ Url: 'https://storage.test/bucket/rota.apk', FileName: 'rota-saha-2.1.0.apk', Size: 31_457_280, Sha256: 'a'.repeat(64) }),
  ),
]

export function setupOwnStoreApi(): void {
  beforeEach(() => {
    Object.assign(ownStoreState, initial())
    server.use(...ownStoreHandlers)
  })
}
