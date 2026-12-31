import { useQuery } from '@tanstack/react-query'
import { apiDelete, apiGet, apiPost, apiPut } from '@/lib/api/http'
import type {
  MarketingOverviewDto,
  MarketingProjectDetailDto,
  MarketingProjectInput,
  MarketingProjectNameDto,
  MarketingProjectsDto,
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

const KEY_PARAMS: Record<ProjectKey['Kind'], string> = {
  project: 'ProjectId',
  app: 'AppId',
  site: 'SiteId',
  group: 'PackageGroupId',
  package: 'PackageId',
}

export const marketingApi = {
  // View.
  overview: (organizationId: number, range: MarketingRange) =>
    apiGet<MarketingOverviewDto>('/marketing/overview', { OrganizationId: organizationId, ...clean(range) }),

  // View. A part of a project answers with its project. 404 when there is no such row.
  project: (organizationId: number, project: ProjectKey, range: MarketingRange) =>
    apiGet<MarketingProjectDetailDto>('/marketing/project', {
      OrganizationId: organizationId,
      [KEY_PARAMS[project.Kind]]: project.Id,
      ...clean(range),
    }),

  // View. The projects put together, and what one can be made of.
  parts: (organizationId: number) => apiGet<MarketingProjectsDto>('/marketing/projects', { OrganizationId: organizationId }),

  // EditContent. A part leaves the project it was in. 409 MarketingProjectExists, 404 MarketingPartNotFound.
  saveProject: (organizationId: number, project: MarketingProjectInput) =>
    apiPut<MarketingProjectNameDto>('/marketing/project', { OrganizationId: organizationId, ...project }),

  // EditContent. Its parts stay, each with a row of its own.
  removeProject: (organizationId: number, projectId: number) =>
    apiDelete<number>('/marketing/project', undefined, { OrganizationId: organizationId, ProjectId: projectId }),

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
  details: ['marketing', 'project'] as const,
  project: (organizationId: number, project: ProjectKey | null, range: MarketingRange) =>
    ['marketing', 'project', organizationId, project, range] as const,
  sources: (organizationId: number) => ['marketing', 'sources', organizationId] as const,
  parts: (organizationId: number) => ['marketing', 'parts', organizationId] as const,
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

export function useMarketingParts(organizationId: number) {
  return useQuery({
    queryKey: marketingKeys.parts(organizationId),
    queryFn: () => marketingApi.parts(organizationId),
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
