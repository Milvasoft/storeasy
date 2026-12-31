import { useQuery } from '@tanstack/react-query'
import { apiDelete, apiGet, apiPost, apiPut, ensureFreshSession } from '@/lib/api/http'
import type {
  StorefrontAppDetailDto,
  StorefrontAppDto,
  StorefrontAppInput,
  StorefrontDownloadDto,
  StorefrontDto,
  StorefrontInput,
  StorefrontOverviewDto,
  StorefrontPageAppDetailDto,
  StorefrontPageDto,
  StorefrontReleaseDto,
} from './types'

// storeasy-api OwnStoreController: the organization's own Android store, for its members.
export const ownStoreApi = {
  // View.
  overview: (organizationId: number) => apiGet<StorefrontOverviewDto>('/ownstore', { OrganizationId: organizationId }),

  // ManageOrganization. 409 StorefrontSlugTaken, 403 StorefrontNotAllowed.
  save: (organizationId: number, store: StorefrontInput) =>
    apiPut<StorefrontDto>('/ownstore', { OrganizationId: organizationId, ...store }),

  // View. 404 StorefrontAppNotFound.
  app: (organizationId: number, storefrontAppId: number) =>
    apiGet<StorefrontAppDetailDto>('/ownstore/app', { OrganizationId: organizationId, StorefrontAppId: storefrontAppId }),

  // EditContent. Without StorefrontAppId a new listing. 409 StorefrontAppExists, 400 StorefrontImageInvalid.
  saveApp: (organizationId: number, app: StorefrontAppInput) =>
    apiPut<StorefrontAppDto>('/ownstore/app', { OrganizationId: organizationId, ...app }),

  // ReleaseProduction. The listing stay in the intake.
  removeApp: (organizationId: number, storefrontAppId: number) =>
    apiDelete<number>('/ownstore/app', undefined, { OrganizationId: organizationId, StorefrontAppId: storefrontAppId }),

  // EditContent. The old link stops working.
  renewLink: (organizationId: number, storefrontAppId: number) =>
    apiPost<StorefrontAppDto>('/ownstore/app/link', { OrganizationId: organizationId, StorefrontAppId: storefrontAppId }),

  // ReleaseProduction. 409 StorefrontVersionNotHigher / StorefrontSignerMismatch / StorefrontPackageMismatch.
  publish: (organizationId: number, storefrontAppId: number, sessionId: number, notes: string) =>
    apiPost<StorefrontReleaseDto>('/ownstore/release', {
      OrganizationId: organizationId,
      StorefrontAppId: storefrontAppId,
      SessionId: sessionId,
      Notes: notes,
    }),

  // ReleaseProduction. Changes the notes, and with MakeCurrent offers this version to visitors.
  updateRelease: (organizationId: number, releaseId: number, change: { Notes?: string; MakeCurrent: boolean }) =>
    apiPut<StorefrontReleaseDto>('/ownstore/release', { OrganizationId: organizationId, ReleaseId: releaseId, ...change }),

  // ReleaseProduction. Removing the current one leaves the app without a download.
  removeRelease: (organizationId: number, releaseId: number) =>
    apiDelete<number>('/ownstore/release', undefined, { OrganizationId: organizationId, ReleaseId: releaseId }),
}

// storeasy-api StorePagesController: what a visitor sees. Anonymous; a signed in member also sees what is for members.
export const storePagesApi = {
  // 404 StorefrontNotFound: no such store, or closed to this visitor.
  store: async (store: string) => {
    await ensureFreshSession()
    return apiGet<StorefrontPageDto>('/storepages', { Store: store })
  },

  // 404 StorefrontAppNotFound.
  app: async (store: string, app: string, key: string | null) => {
    await ensureFreshSession()
    return apiGet<StorefrontPageAppDetailDto>('/storepages/app', { Store: store, App: app, Key: key })
  },

  // Counts the download and answers a signed address that lives an hour.
  download: async (store: string, app: string, key: string | null) => {
    await ensureFreshSession()
    return apiPost<StorefrontDownloadDto>('/storepages/download', { Store: store, App: app, Key: key })
  },
}

export const ownStoreKeys = {
  all: ['own-store'] as const,
  overview: (organizationId: number) => ['own-store', 'overview', organizationId] as const,
  app: (organizationId: number, storefrontAppId: number) => ['own-store', 'app', organizationId, storefrontAppId] as const,
  page: (store: string, member: boolean) => ['store-page', store, member] as const,
  pageApp: (store: string, app: string, key: string | null, member: boolean) => ['store-page', store, app, key, member] as const,
}

export function useOwnStore(organizationId: number) {
  return useQuery({ queryKey: ownStoreKeys.overview(organizationId), queryFn: () => ownStoreApi.overview(organizationId) })
}

export function useOwnStoreApp(organizationId: number, storefrontAppId: number) {
  return useQuery({
    queryKey: ownStoreKeys.app(organizationId, storefrontAppId),
    queryFn: () => ownStoreApi.app(organizationId, storefrontAppId),
  })
}
