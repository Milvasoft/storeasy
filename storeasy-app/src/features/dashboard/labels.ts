import type { BadgeTone } from '@/components/ui/Badge'
import { cultureOf, type Lang } from '@/lib/i18n/lang'
import { MetricFeedStatus } from '@/features/store-metrics/types'
import type { DashboardDictionary } from './i18n'
import { RevenueProductType } from './types'

// Formats and labels of the dashboard and revenue screens.

/** An amount in a currency ("₺1.234,50" / "$1,234.50"); "-" when there is none. */
export function formatMoney(value: number | null | undefined, currency: string, lang: Lang): string {
  if (value == null) {
    return '-'
  }
  try {
    return new Intl.NumberFormat(cultureOf(lang), { style: 'currency', currency, maximumFractionDigits: 2 }).format(value)
  } catch {
    return `${new Intl.NumberFormat(cultureOf(lang), { maximumFractionDigits: 2 }).format(value)} ${currency}`
  }
}

/** A whole number ("1.234"); "-" when there is none. */
export function formatCount(value: number | null | undefined, lang: Lang): string {
  return value == null ? '-' : new Intl.NumberFormat(cultureOf(lang), { maximumFractionDigits: 0 }).format(value)
}

/** A rating out of five with one decimal ("4,6"); "-" when there is none. */
export function formatRating(value: number | null | undefined, lang: Lang): string {
  return value == null ? '-' : new Intl.NumberFormat(cultureOf(lang), { minimumFractionDigits: 1, maximumFractionDigits: 1 }).format(value)
}

/** A share as a percentage ("%5,2" / "5.2%"); "-" when there is none. */
export function formatShare(value: number | null | undefined, lang: Lang): string {
  return value == null ? '-' : new Intl.NumberFormat(cultureOf(lang), { style: 'percent', maximumFractionDigits: 1 }).format(value)
}

export const PRODUCT_TYPES: RevenueProductType[] = Object.values(RevenueProductType)

const PRODUCT_TYPE_KEY: Record<RevenueProductType, keyof DashboardDictionary['revenue']['productType']> = {
  [RevenueProductType.App]: 'App',
  [RevenueProductType.InApp]: 'InApp',
  [RevenueProductType.Subscription]: 'Subscription',
  [RevenueProductType.Other]: 'Other',
}

/** The product type of a slice, by its enum value or its name ("Subscription"). */
export function productTypeLabel(type: RevenueProductType | string, t: DashboardDictionary): string {
  const key = typeof type === 'number' ? PRODUCT_TYPE_KEY[type] : (type as keyof DashboardDictionary['revenue']['productType'])
  return t.revenue.productType[key] ?? t.revenue.productType.Other
}

/** The label and tone of a revenue feed's status. */
export function revenueFeedStatusView(status: MetricFeedStatus, t: DashboardDictionary): { label: string; tone: BadgeTone } {
  switch (status) {
    case MetricFeedStatus.Waiting:
      return { label: t.sources.status.waiting, tone: 'info' }
    case MetricFeedStatus.Active:
      return { label: t.sources.status.active, tone: 'success' }
    case MetricFeedStatus.NeedsSetup:
      return { label: t.sources.status.needsSetup, tone: 'warning' }
    case MetricFeedStatus.AccessDenied:
      return { label: t.sources.status.accessDenied, tone: 'danger' }
    case MetricFeedStatus.Failed:
      return { label: t.sources.status.failed, tone: 'danger' }
    default:
      return { label: t.sources.status.notEnabled, tone: 'neutral' }
  }
}
