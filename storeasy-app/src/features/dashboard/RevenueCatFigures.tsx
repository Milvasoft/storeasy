import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { useDashboardText } from './i18n'
import { formatCount, formatMoney } from './labels'
import type { RevenueCatFiguresDto } from './types'

// RevenueCat's own figures (MRR, subscriptions, trials), labelled by their source and kept apart from the store reports.

/** The RevenueCat figures as a row of small tiles; a figure RevenueCat did not report is left out. */
export function RevenueCatFigures({ figures, currency }: { figures: RevenueCatFiguresDto; currency: string }) {
  const t = useDashboardText()
  const { lang } = useI18n()
  const format = useFormat()
  const items: Array<{ key: string; label: string; value: string | null }> = [
    { key: 'mrr', label: t.revenueCat.mrr, value: figures.Mrr == null ? null : formatMoney(figures.Mrr, currency, lang) },
    {
      key: 'period',
      label: t.revenueCat.periodRevenue,
      value: figures.PeriodRevenue == null ? null : formatMoney(figures.PeriodRevenue, currency, lang),
    },
    {
      key: 'revenue28',
      label: t.revenueCat.revenue28,
      value: figures.Revenue28Days == null ? null : formatMoney(figures.Revenue28Days, currency, lang),
    },
    {
      key: 'subscriptions',
      label: t.revenueCat.activeSubscriptions,
      value: figures.ActiveSubscriptions == null ? null : formatCount(figures.ActiveSubscriptions, lang),
    },
    {
      key: 'trials',
      label: t.revenueCat.activeTrials,
      value: figures.ActiveTrials == null ? null : formatCount(figures.ActiveTrials, lang),
    },
    {
      key: 'customers',
      label: t.revenueCat.newCustomers,
      value: figures.NewCustomers == null ? null : formatCount(figures.NewCustomers, lang),
    },
  ]
  const shown = items.filter((item) => item.value != null)

  return (
    <div className="grid gap-2">
      <dl className="m-0 grid grid-cols-2 gap-3 md:grid-cols-3 xl:grid-cols-6">
        {shown.map((item) => (
          <div key={item.key} className="grid gap-0.5">
            <dt className="text-xs text-fg2">{item.label}</dt>
            <dd className="m-0 text-lg font-semibold tabular-nums">{item.value}</dd>
          </div>
        ))}
      </dl>
      <span className="text-xs text-fg3">
        {t.source.revenueCat}
        {figures.Date ? ` · ${interpolate(t.revenueCat.asOf, { date: format.date(figures.Date) })}` : null}
      </span>
    </div>
  )
}
