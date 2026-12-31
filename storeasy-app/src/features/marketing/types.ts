import type { ConnectionStatus, DateOnly, IsoDateTime } from '@/lib/api/types'
import type { DashboardFigureDto, DashboardRange } from '@/features/dashboard/types'
import type { PackageRegistry } from '@/features/registries/types'

// storeasy-api MarketingController DTOs (Storeasy.Application.Dtos.MarketingDtos). A figure without a value has no source.

export type MarketingRange = DashboardRange

export interface OpenPanelConnectionDto {
  BaseUrl: string
  ClientId: string
  // Every OpenPanel project gets a site here by itself.
  FollowProjects: boolean
  Status: ConnectionStatus
  LastVerifiedDate: IsoDateTime | null
  LastVerifyError: string | null
}

export interface OpenPanelProjectDto {
  Id: string
  Name: string
  Url: string | null
  // The marketing site that uses it.
  SiteId: number | null
}

export interface MarketingSiteDto {
  Id: number
  // null: a site without an app.
  AppId: number | null
  Name: string
  Url: string | null
  ProjectId: string
  ProjectName: string | null
  DashboardUrl: string | null
  // Latest day with Google Search data; null while Search Console is not connected to the project.
  SearchLatestDate: DateOnly | null
  SyncedDate: IsoDateTime | null
  SyncError: string | null
}

export interface MarketingSourcesDto {
  Connection: OpenPanelConnectionDto | null
  Sites: MarketingSiteDto[]
}

export interface MarketingFiguresDto {
  Visits: DashboardFigureDto
  SearchClicks: DashboardFigureDto
  SearchImpressions: DashboardFigureDto
  // Lower is better; no change is given.
  SearchPosition: DashboardFigureDto
  StorePageViews: DashboardFigureDto
  // Of the apps: the stores and the organization's own store.
  Downloads: DashboardFigureDto
  // Of the packages, as their registries count them.
  PackageDownloads: DashboardFigureDto
  Revenue: DashboardFigureDto
}

export interface MarketingDayDto {
  Date: DateOnly
  Visits: number | null
  SearchClicks: number | null
  Downloads: number | null
  PackageDownloads: number | null
  Revenue: number | null
}

export interface MarketingAppDto {
  Id: number
  Name: string
  IconUrl: string | null
}

export interface MarketingPackageDto {
  Id: number
  Name: string
  Registry: PackageRegistry
}

// A row of the screen. One of the ids is set: a project put together by the organization, or an app, site, package group
// or package that belongs to none.
export interface MarketingProjectDto {
  ProjectId: number | null
  AppId: number | null
  SiteId: number | null
  PackageGroupId: number | null
  PackageId: number | null
  Name: string
  IconUrl: string | null
  Apps: MarketingAppDto[]
  Sites: MarketingSiteDto[]
  Packages: MarketingPackageDto[]
  Figures: MarketingFiguresDto
}

export interface MarketingOverviewDto {
  From: DateOnly
  To: DateOnly
  PreviousFrom: DateOnly
  PreviousTo: DateOnly
  Currency: string
  HasConnection: boolean
  HasRevenueSource: boolean
  SearchThrough: DateOnly | null
  Totals: MarketingFiguresDto
  Daily: MarketingDayDto[]
  Projects: MarketingProjectDto[]
}

export interface SiteEngagementDto {
  PagesPerVisit: number
  // 0 to 1.
  BounceRate: number
  VisitSeconds: number
}

export interface SiteHighlight {
  // null: a direct visit.
  Name: string | null
  Count: number
  Impressions: number | null
  Position: number | null
}

export interface SiteHighlights {
  From: DateOnly
  To: DateOnly
  Referrers: SiteHighlight[]
  Queries: SiteHighlight[]
  Pages: SiteHighlight[]
}

export interface MarketingSiteDetailDto {
  Site: MarketingSiteDto
  Figures: MarketingFiguresDto
  Engagement: SiteEngagementDto | null
  Highlights: SiteHighlights | null
}

export interface MarketingPackageDetailDto {
  Package: MarketingPackageDto
  Downloads: DashboardFigureDto
  TotalDownloads: number | null
}

export interface MarketingProjectDetailDto {
  From: DateOnly
  To: DateOnly
  Currency: string
  SearchThrough: DateOnly | null
  Project: MarketingProjectDto
  Daily: MarketingDayDto[]
  Sites: MarketingSiteDetailDto[]
  Packages: MarketingPackageDetailDto[]
}

// Storeasy.Domain.Enums.MarketingPartKind.
export const MarketingPartKind = { App: 1, Site: 2, PackageGroup: 3, Package: 4 } as const
export type MarketingPartKind = (typeof MarketingPartKind)[keyof typeof MarketingPartKind]

export interface MarketingPart {
  Kind: MarketingPartKind
  Id: number
}

export interface MarketingPartDto extends MarketingPart {
  Name: string
  Url: string | null
  Registry: PackageRegistry | null
  // The project it is in; null when it has a row of its own.
  ProjectId: number | null
}

export interface MarketingProjectNameDto {
  Id: number
  Name: string
}

export interface MarketingProjectsDto {
  Projects: MarketingProjectNameDto[]
  Parts: MarketingPartDto[]
}

export interface MarketingProjectInput {
  ProjectId?: number
  Name: string
  Parts: MarketingPart[]
}

export interface OpenPanelConnectionInput {
  BaseUrl: string
  ClientId: string
  // Empty keeps the saved one, while neither the address nor the client id changes.
  ClientSecret?: string
  FollowProjects: boolean
}

export interface MarketingSiteInput {
  SiteId?: number
  AppId?: number
  Name: string
  Url?: string
  ProjectId: string
}

// A row of the screen, by what it is.
export interface ProjectKey {
  Kind: 'project' | 'app' | 'site' | 'group' | 'package'
  Id: number
}
