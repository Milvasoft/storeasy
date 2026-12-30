import type { ConnectionStatus, DateOnly, IsoDateTime } from '@/lib/api/types'
import type { DashboardFigureDto, DashboardRange } from '@/features/dashboard/types'

// storeasy-api MarketingController DTOs (Storeasy.Application.Dtos.MarketingDtos). A figure without a value has no source.

export type MarketingRange = DashboardRange

export interface OpenPanelConnectionDto {
  BaseUrl: string
  ClientId: string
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
  // null: a site without a store app.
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
  Downloads: DashboardFigureDto
  Revenue: DashboardFigureDto
}

export interface MarketingDayDto {
  Date: DateOnly
  Visits: number | null
  SearchClicks: number | null
  Downloads: number | null
  Revenue: number | null
}

export interface MarketingProjectDto {
  AppId: number | null
  SiteId: number | null
  Name: string
  IconUrl: string | null
  Sites: MarketingSiteDto[]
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

export interface MarketingProjectDetailDto {
  From: DateOnly
  To: DateOnly
  Currency: string
  SearchThrough: DateOnly | null
  Project: MarketingProjectDto
  Daily: MarketingDayDto[]
  Sites: MarketingSiteDetailDto[]
}

export interface OpenPanelConnectionInput {
  BaseUrl: string
  ClientId: string
  // Empty keeps the saved one, while neither the address nor the client id changes.
  ClientSecret?: string
}

export interface MarketingSiteInput {
  SiteId?: number
  AppId?: number
  Name: string
  Url?: string
  ProjectId: string
}

// A project of the screen: an app, or a site without one.
export type ProjectKey = { AppId: number } | { SiteId: number }
