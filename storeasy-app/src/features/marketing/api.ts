import { useQuery } from '@tanstack/react-query'
import { apiDelete, apiGet, apiPost, apiPut } from '@/lib/api/http'
import type {
  MarketingOverviewDto,
  MarketingProjectDetailDto,
  MarketingRange,
  MarketingSiteDto,
  MarketingSiteInput,
  MarketingSourcesDto,
  OpenPanelConnectionDto,
  OpenPanelConnectionInput,
  OpenPanelProjectDto,
  ProjectKey,
} from './types'

// storeasy-api MarketingController. The figures are storeasy's own daily rows; only saving the connection, listing the
// OpenPanel projects and picking one for a site ask OpenPanel.
export const marketingApi = {
  // View.
  overview: (organizationId: number, range: MarketingRange) =>
    apiGet<MarketingOverviewDto>('/marketing/overview', { OrganizationId: organizationId, ...clean(range) }),

  // View. 404 AppNotFound / MarketingSiteNotFound.
  project: (organizationId: number, project: ProjectKey, range: MarketingRange) =>
    apiGet<MarketingProjectDetailDto>('/marketing/project', { OrganizationId: organizationId, ...project, ...clean(range) }),

  // View. The connection (never its secret) and the sites with the state of their last read.
  sources: (organizationId: number) => apiGet<MarketingSourcesDto>('/marketing/sources', { OrganizationId: organizationId }),

  // EditContent. Read only job; 429 past 30 an hour. Returns the job ids. 400 OpenPanelConnectionMissing.
  sync: (organizationId: number) => apiPost<number[]>('/marketing/sync', { OrganizationId: organizationId }),

  // ManageConnections. Checked with a read call, the secret is stored encrypted. 400 OpenPanelAddressInvalid /
  // OpenPanelClientInvalid / OpenPanelClientRejected / OpenPanelSecretRequired, 502 OpenPanelUnreachable.
  saveConnection: (organizationId: number, connection: OpenPanelConnectionInput) =>
    apiPut<OpenPanelConnectionDto>('/marketing/openpanel/connection', { OrganizationId: organizationId, ...connection }),

  // ManageConnections. The sites and the days already read stay.
  removeConnection: (organizationId: number) =>
    apiDelete<number>('/marketing/openpanel/connection', undefined, { OrganizationId: organizationId }),

  // View. Asks OpenPanel; 429 past 120 an hour.
  projects: (organizationId: number) => apiGet<OpenPanelProjectDto[]>('/marketing/openpanel/projects', { OrganizationId: organizationId }),

  // EditContent. Another project starts the site's history again. 409 MarketingSiteExists, 404 OpenPanelProjectNotFound.
  saveSite: (organizationId: number, site: MarketingSiteInput) =>
    apiPut<MarketingSiteDto>('/marketing/site', { OrganizationId: organizationId, ...site }),

  // EditContent. The daily figures of the site go with it; nothing changes in OpenPanel.
  removeSite: (organizationId: number, siteId: number) =>
    apiDelete<number>('/marketing/site', undefined, { OrganizationId: organizationId, SiteId: siteId }),
}

function clean(range: MarketingRange): Record<string, string | number> {
  return Object.fromEntries(Object.entries(range).filter(([, item]) => item != null && item !== '')) as Record<string, string | number>
}

export const marketingKeys = {
  all: ['marketing'] as const,
  overview: (organizationId: number, range: MarketingRange) => ['marketing', 'overview', organizationId, range] as const,
  project: (organizationId: number, project: ProjectKey | null, range: MarketingRange) =>
    ['marketing', 'project', organizationId, project, range] as const,
  sources: (organizationId: number) => ['marketing', 'sources', organizationId] as const,
  // Apart from the rest: a finished read must not ask OpenPanel for its projects again.
  projects: (organizationId: number) => ['marketing-openpanel-projects', organizationId] as const,
}

export function useMarketingOverview(organizationId: number, range: MarketingRange) {
  return useQuery({
    queryKey: marketingKeys.overview(organizationId, range),
    queryFn: () => marketingApi.overview(organizationId, range),
    placeholderData: (previous) => previous,
  })
}

export function useMarketingProject(organizationId: number, project: ProjectKey | null, range: MarketingRange) {
  return useQuery({
    queryKey: marketingKeys.project(organizationId, project, range),
    queryFn: () => marketingApi.project(organizationId, project as ProjectKey, range),
    enabled: project != null,
  })
}

export function useMarketingSources(organizationId: number) {
  return useQuery({
    queryKey: marketingKeys.sources(organizationId),
    queryFn: () => marketingApi.sources(organizationId),
  })
}

export function useOpenPanelProjects(organizationId: number, enabled: boolean) {
  return useQuery({
    queryKey: marketingKeys.projects(organizationId),
    queryFn: () => marketingApi.projects(organizationId),
    enabled,
    retry: false,
  })
}
