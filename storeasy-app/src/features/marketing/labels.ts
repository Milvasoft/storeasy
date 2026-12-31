import { cultureOf, type Lang } from '@/lib/i18n/lang'
import { formatCount, formatMoney } from '@/features/dashboard/labels'
import type { MarketingDayDto, MarketingFiguresDto, MarketingProjectDto, ProjectKey } from './types'

// The figures with a value per day, in the order of the tiles and the chart choices.
export const DAILY_METRICS = ['Visits', 'SearchClicks', 'Downloads', 'PackageDownloads', 'Revenue'] as const

export type DailyMetric = (typeof DAILY_METRICS)[number]

/** A daily figure as text: money in the reporting currency, the rest whole numbers. */
export function formatDaily(metric: DailyMetric, value: number | null | undefined, currency: string, lang: Lang): string {
  return metric === 'Revenue' ? formatMoney(value, currency, lang) : formatCount(value, lang)
}

type Contents = Pick<MarketingProjectDto, 'Apps' | 'Sites' | 'Packages'>

/** The metrics that mean something for these contents: a website has no store downloads, a package no visits. */
export function metricsOf({ Apps, Sites, Packages }: Contents): DailyMetric[] {
  return DAILY_METRICS.filter((metric) =>
    metric === 'Visits' || metric === 'SearchClicks'
      ? Sites.length > 0
      : metric === 'PackageDownloads'
        ? Packages.length > 0
        : Apps.length > 0,
  )
}

/** The metrics of the whole screen. Visits and searches are always there: every project can have a site. */
export function metricsOfAll(projects: MarketingProjectDto[]): DailyMetric[] {
  const all = new Set<DailyMetric>(['Visits', 'SearchClicks', ...projects.flatMap(metricsOf)])
  return DAILY_METRICS.filter((metric) => all.has(metric))
}

/** The first metric with a source; a chart of the others would be empty. */
export function firstWithSource(metrics: DailyMetric[], figures: MarketingFiguresDto): DailyMetric {
  return metrics.find((metric) => figures[metric].Value != null) ?? metrics[0]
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

/** Which row a project is. */
export function keyOf(project: MarketingProjectDto): ProjectKey {
  return project.ProjectId != null
    ? { Kind: 'project', Id: project.ProjectId }
    : project.AppId != null
      ? { Kind: 'app', Id: project.AppId }
      : project.SiteId != null
        ? { Kind: 'site', Id: project.SiteId }
        : project.PackageGroupId != null
          ? { Kind: 'group', Id: project.PackageGroupId }
          : { Kind: 'package', Id: project.PackageId as number }
}

/** The query of a project in the page's address, so an open detail can be linked to. */
export function projectParam(project: ProjectKey): string {
  return `${project.Kind}-${project.Id}`
}

export function parseProjectParam(value: string | null): ProjectKey | null {
  const match = /^(project|app|site|group|package)-(\d+)$/.exec(value ?? '')
  return match ? { Kind: match[1] as ProjectKey['Kind'], Id: Number(match[2]) } : null
}
