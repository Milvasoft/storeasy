import { cultureOf, type Lang } from '@/lib/i18n/lang'
import { formatCount, formatMoney } from '@/features/dashboard/labels'
import type { MarketingDayDto, MarketingFiguresDto, ProjectKey } from './types'

// The figures with a value per day, in the order of the tiles and the chart choices.
export const DAILY_METRICS = ['Visits', 'SearchClicks', 'Downloads', 'Revenue'] as const

export type DailyMetric = (typeof DAILY_METRICS)[number]

/** A daily figure as text: money in the reporting currency, the rest whole numbers. */
export function formatDaily(metric: DailyMetric, value: number | null | undefined, currency: string, lang: Lang): string {
  return metric === 'Revenue' ? formatMoney(value, currency, lang) : formatCount(value, lang)
}

/** The metrics a project has a source for; a chart of the others would be empty. */
export function metricsWithSource(figures: MarketingFiguresDto): DailyMetric[] {
  return DAILY_METRICS.filter((metric) => figures[metric].Value != null)
}

export function dailyPoints(days: MarketingDayDto[], metric: DailyMetric) {
  return days.map((day) => ({ date: day.Date, value: day[metric] }))
}

/** One decimal ("4,2"); "-" when there is none. */
export function formatDecimal(value: number | null | undefined, lang: Lang): string {
  return value == null ? '-' : new Intl.NumberFormat(cultureOf(lang), { minimumFractionDigits: 1, maximumFractionDigits: 1 }).format(value)
}

/** The length of a visit as minutes and seconds ("1:05"). */
export function formatDuration(seconds: number): string {
  const whole = Math.max(0, Math.round(seconds))
  return `${Math.floor(whole / 60)}:${String(whole % 60).padStart(2, '0')}`
}

/** The address without its scheme, as people say it ("mola.example/tr"). */
export function siteHost(url: string): string {
  return url.replace(/^https?:\/\//, '').replace(/\/$/, '')
}

/** The query of a project in the page's address, so an open detail can be linked to. */
export function projectParam(project: ProjectKey): string {
  return 'AppId' in project ? `app-${project.AppId}` : `site-${project.SiteId}`
}

export function parseProjectParam(value: string | null): ProjectKey | null {
  const match = /^(app|site)-(\d+)$/.exec(value ?? '')
  if (!match) {
    return null
  }
  return match[1] === 'app' ? { AppId: Number(match[2]) } : { SiteId: Number(match[2]) }
}
