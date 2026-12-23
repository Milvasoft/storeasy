import { useQuery } from '@tanstack/react-query'
import { apiDelete, apiGet, apiPost, apiPut } from '@/lib/api/http'
import type {
  DashboardDto,
  DashboardRange,
  RevenueCatConnectionDto,
  RevenueCatProjectDto,
  RevenueFilter,
  RevenueReportDto,
  RevenueSourcesDto,
} from './types'

// storeasy-api DashboardController. Every store read is read only (sales reports, RevenueCat metrics); the writes are
// storeasy's own settings: the vendor number, the reporting currency, the RevenueCat keys and project links.
export const dashboardApi = {
  // View. 400 when the range is reversed or longer than 366 days.
  summary: (organizationId: number, range: DashboardRange) =>
    apiGet<DashboardDto>('/dashboard/summary', { OrganizationId: organizationId, ...clean(range) }),

  // View. 404 AppNotFound for an app of another organization.
  revenue: (organizationId: number, filter: RevenueFilter) =>
    apiGet<RevenueReportDto>('/dashboard/revenue', { OrganizationId: organizationId, ...clean(filter) }),

  // View.
  sources: (organizationId: number) => apiGet<RevenueSourcesDto>('/dashboard/revenue/sources', { OrganizationId: organizationId }),

  // EditContent. Read only jobs (sales reports, RevenueCat); 429 past 30 an hour. Returns the job ids.
  sync: (organizationId: number) => apiPost<number[]>('/dashboard/revenue/sync', { OrganizationId: organizationId }),

  // ManageConnections. App Store connections only; empty clears it. 400 VendorNumberInvalid / VendorNumberAppleOnly.
  setVendorNumber: (organizationId: number, connectionId: number, vendorNumber: string) =>
    apiPut<string | null>('/dashboard/revenue/vendor-number', {
      OrganizationId: organizationId,
      ConnectionId: connectionId,
      VendorNumber: vendorNumber,
    }),

  // ManageOrganization. 400 ReportingCurrencyInvalid.
  setCurrency: (organizationId: number, currency: string) =>
    apiPut<string>('/dashboard/revenue/currency', { OrganizationId: organizationId, Currency: currency }),

  // ManageConnections. Adds a key, or changes the key or the name of ConnectionId (an empty key keeps it). The secret API
  // key (v2) is verified with a read call and stored encrypted; only its fingerprint comes back. 400 RevenueCatKeyInvalid /
  // RevenueCatKeyRejected / RevenueCatNameInvalid, 409 RevenueCatKeyExists / RevenueCatNameTaken, 502 RevenueCatUnreachable.
  saveRevenueCat: (organizationId: number, change: { connectionId?: number; name?: string; key?: string }) =>
    apiPost<RevenueCatConnectionDto>('/dashboard/revenuecat/connection', {
      OrganizationId: organizationId,
      ConnectionId: change.connectionId,
      Name: change.name || undefined,
      Key: change.key || undefined,
    }),

  // ManageConnections. Only that key's project links go with it. 404 RevenueCatConnectionNotFound.
  removeRevenueCat: (organizationId: number, connectionId: number) =>
    apiDelete<number>('/dashboard/revenuecat/connection', undefined, { OrganizationId: organizationId, ConnectionId: connectionId }),

  // View. The projects the keys can read, with the app each is linked to; a refused key leaves out its own projects only.
  // 404 RevenueCatConnectionMissing.
  projects: (organizationId: number) =>
    apiGet<RevenueCatProjectDto[]>('/dashboard/revenuecat/projects', { OrganizationId: organizationId }),

  // EditContent. An empty project id unlinks. 404 RevenueCatProjectNotFound.
  linkProject: (organizationId: number, appId: number, projectId: string, connectionId?: number) =>
    apiPut<RevenueCatProjectDto | null>('/dashboard/revenuecat/project', {
      OrganizationId: organizationId,
      AppId: appId,
      ProjectId: projectId,
      ConnectionId: connectionId,
    }),
}

function clean<T extends object>(value: T): Record<string, string | number> {
  return Object.fromEntries(Object.entries(value).filter(([, item]) => item != null && item !== '')) as Record<string, string | number>
}

export const dashboardKeys = {
  all: ['dashboard'] as const,
  summary: (organizationId: number, range: DashboardRange) => ['dashboard', 'summary', organizationId, range] as const,
  revenue: (organizationId: number, filter: RevenueFilter) => ['dashboard', 'revenue', organizationId, filter] as const,
  sources: (organizationId: number) => ['dashboard', 'sources', organizationId] as const,
  projects: (organizationId: number) => ['dashboard', 'projects', organizationId] as const,
}

export function useDashboard(organizationId: number, range: DashboardRange) {
  return useQuery({
    queryKey: dashboardKeys.summary(organizationId, range),
    queryFn: () => dashboardApi.summary(organizationId, range),
    placeholderData: (previous) => previous,
  })
}

export function useRevenue(organizationId: number, filter: RevenueFilter) {
  return useQuery({
    queryKey: dashboardKeys.revenue(organizationId, filter),
    queryFn: () => dashboardApi.revenue(organizationId, filter),
    placeholderData: (previous) => previous,
  })
}

export function useRevenueSources(organizationId: number) {
  return useQuery({
    queryKey: dashboardKeys.sources(organizationId),
    queryFn: () => dashboardApi.sources(organizationId),
  })
}

export function useRevenueCatProjects(organizationId: number, enabled: boolean) {
  return useQuery({
    queryKey: dashboardKeys.projects(organizationId),
    queryFn: () => dashboardApi.projects(organizationId),
    enabled,
  })
}
