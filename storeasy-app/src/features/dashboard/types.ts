import type { ConnectionStatus, DateOnly, IsoDateTime, StoreKind } from '@/lib/api/types'
import type { MetricFeedStatus } from '@/features/store-metrics/types'

// The dashboard and revenue contract (storeasy-api DashboardController, Application/Dtos/RevenueDtos). Amounts are in the
// organization's reporting currency; Proceeds is what the developer receives, Sales what customers paid.

// Storeasy.Domain.Enums.RevenueProductType: what a sales report row sold.
export const RevenueProductType = { App: 1, InApp: 2, Subscription: 3, Other: 4 } as const
export type RevenueProductType = (typeof RevenueProductType)[keyof typeof RevenueProductType]

// The range of a read: the last Days days ending yesterday, or From to To.
export interface DashboardRange {
  Days?: number | null
  From?: DateOnly | null
  To?: DateOnly | null
}

export interface RevenueFilter extends DashboardRange {
  AppId?: number | null
  Store?: StoreKind | null
  Country?: string | null
  ProductType?: RevenueProductType | null
}

export interface RevenueFeedDto {
  ConnectionId: number
  ConnectionName: string
  Store: StoreKind
  Status: MetricFeedStatus
  // App Store: the vendor number the sales reports are read with.
  VendorNumber: string | null
  // Google Play: the reports bucket (shared with store performance).
  ReportBucket: string | null
  LastSucceededDate: IsoDateTime | null
  LatestDataDate: DateOnly | null
  LastError: string | null
  // App Store: the latest day of the subscription reports (null without subscriptions) and why they could not be read.
  SubscriptionLatestDate: DateOnly | null
  SubscriptionError: string | null
  // False for a store without an official revenue API (Microsoft Store).
  Supported: boolean
}

export interface RevenueCatConnectionDto {
  Id: number
  Name: string
  Fingerprint: string
  Status: ConnectionStatus
  LastVerifiedDate: IsoDateTime | null
  LastVerifyError: string | null
}

export interface RevenueCatProjectDto {
  Id: string
  Name: string
  // The storeasy app the project is linked to, if any.
  AppId: number | null
  // The RevenueCat key that reaches the project.
  ConnectionId: number
  ConnectionName: string | null
  SyncedDate: IsoDateTime | null
  SyncError: string | null
}

export interface RevenueSourcesDto {
  ReportingCurrency: string
  ReportingCurrencies: string[]
  Feeds: RevenueFeedDto[]
  // The first key, kept for older clients; RevenueCatConnections has every one.
  RevenueCat: RevenueCatConnectionDto | null
  RevenueCatConnections: RevenueCatConnectionDto[]
  RevenueCatLinks: RevenueCatProjectDto[]
  // The latest ECB rate day storeasy holds.
  RatesDate: DateOnly | null
}

export interface RevenueSliceDto {
  Key: string
  Label: string | null
  Proceeds: number
  Sales: number
  Units: number
}

export interface RevenueDayDto {
  Date: DateOnly
  Proceeds: number
  Sales: number
  Units: number
  ByApp: Record<string, number>
}

// RevenueCat's own figures, apart from the store reports (never added to them).
export interface RevenueCatFiguresDto {
  Date: DateOnly | null
  Mrr: number | null
  Revenue28Days: number | null
  PeriodRevenue: number | null
  ActiveSubscriptions: number | null
  ActiveTrials: number | null
  NewCustomers: number | null
}

export interface SubscriptionEventDto {
  // As Apple names it, in English.
  Name: string
  Quantity: number
}

export interface SubscriptionProductDto {
  Id: string
  Name: string | null
  AppId: number | null
  // The standard duration as Apple writes it ("1 Month").
  Duration: string | null
  ActiveSubscriptions: number
  ActiveTrials: number
  PaidOffers: number
  BillingRetry: number
  GracePeriod: number
  MrrProceeds: number | null
  MrrSales: number | null
}

// The App Store subscription reports, apart from the store revenue and RevenueCat: the same purchases seen another way.
// The counts are of Date, the rest is of the period.
export interface SubscriptionFiguresDto {
  Date: DateOnly | null
  ActiveSubscriptions: number
  PreviousActiveSubscriptions: number | null
  ActiveTrials: number
  PaidOffers: number
  MarketingOptIns: number
  BillingRetry: number
  GracePeriod: number
  // Estimates for the standard price subscriptions MrrSubscriptions counts: after Apple's commission, and at the customer price.
  MrrProceeds: number | null
  MrrSales: number | null
  MrrSubscriptions: number
  NewSubscriptions: number
  TrialStarts: number
  OfferStarts: number
  TrialConversions: number
  TrialConversion: number | null
  Renewals: number
  Cancellations: number
  TrialCancellations: number
  Reactivations: number
  Refunds: number
  Churn: number | null
  // Only on a total, empty per app.
  Events: SubscriptionEventDto[]
  Products: SubscriptionProductDto[]
}

export interface RevenueReportDto {
  From: DateOnly
  To: DateOnly
  Currency: string
  Proceeds: number
  PreviousProceeds: number
  ProceedsChange: number | null
  Sales: number
  Units: number
  // Some of the proceeds are Play estimates until the earnings report arrives.
  Estimated: boolean
  // Currencies without an ECB rate, left out of the totals.
  Unconverted: string[]
  Daily: RevenueDayDto[]
  ByCountry: RevenueSliceDto[]
  ByProductType: RevenueSliceDto[]
  ByApp: RevenueSliceDto[]
  ByStore: RevenueSliceDto[]
  PreviousByApp: RevenueSliceDto[]
  PreviousUnits: number
  RevenueCat: RevenueCatFiguresDto | null
  RevenueCatByApp: Record<string, RevenueCatFiguresDto>
  // null without subscriptions, or with a filter the reports cannot answer (country, another store or product type).
  Subscriptions: SubscriptionFiguresDto | null
  SubscriptionsByApp: Record<string, SubscriptionFiguresDto>
}

export interface DashboardFigureDto {
  Value: number | null
  Previous: number | null
  // Fraction against the previous period (0.25 is 25 percent more); null when there is nothing to compare with.
  Change: number | null
}

export interface DashboardVersionDto {
  Store: StoreKind
  Version: string | null
  State: string | null
  ChangedDate: IsoDateTime
}

export interface DashboardAppDto {
  AppId: number
  Name: string
  IconUrl: string | null
  Revenue: DashboardFigureDto
  Downloads: DashboardFigureDto
  AverageRating: number | null
  NewReviews: number
  Versions: DashboardVersionDto[]
  OpenRejections: number
  LastReleaseDate: IsoDateTime | null
  RevenueCat: RevenueCatFiguresDto | null
  Subscriptions: SubscriptionFiguresDto | null
}

export interface DashboardDayDto {
  Date: DateOnly
  Revenue: number
  Downloads: number
  RevenueByApp: Record<string, number>
  DownloadsByApp: Record<string, number>
}

export type AttentionKind = 'credential' | 'rejection' | 'job' | 'eas' | 'plan' | 'package' | 'compliance'

export interface AttentionItemDto {
  Kind: AttentionKind
  Title: string | null
  Detail: string | null
  AppId: number | null
  Link: string
  Date: IsoDateTime | null
  Severity: 'danger' | 'warning'
}

export interface DashboardDto {
  From: DateOnly
  To: DateOnly
  PreviousFrom: DateOnly
  PreviousTo: DateOnly
  Currency: string
  Revenue: DashboardFigureDto
  Units: DashboardFigureDto
  Downloads: DashboardFigureDto
  PageViews: DashboardFigureDto
  Conversion: DashboardFigureDto
  AverageRating: DashboardFigureDto
  NewReviews: DashboardFigureDto
  RevenueCat: RevenueCatFiguresDto | null
  Subscriptions: SubscriptionFiguresDto | null
  RevenueEstimated: boolean
  Unconverted: string[]
  // A store report feed is active, so a zero revenue is a real zero.
  HasRevenueSource: boolean
  Daily: DashboardDayDto[]
  Apps: DashboardAppDto[]
  Attention: AttentionItemDto[]
}
