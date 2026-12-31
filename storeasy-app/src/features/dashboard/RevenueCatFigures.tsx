import { Stat, StatGrid } from '@/components/ui/Stats'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { useDashboardText } from './i18n'
import { formatCount, formatMoney } from './labels'
import type { RevenueCatFiguresDto } from './types'

// RevenueCat's own figures (MRR, subscriptions, trials), labelled by their source and kept apart from the store reports.

/** The RevenueCat figures side by side; a figure RevenueCat did not report is left out. */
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
    <div className="grid gap-3">
      <StatGrid className="grid-cols-2 md:grid-cols-3 xl:grid-cols-6">
        {shown.map((item) => (
          <Stat key={item.key} label={item.label} value={item.value} />
        ))}
      </StatGrid>
      <span className="text-xs text-fg3">
        {t.source.revenueCat}
        {figures.Date ? ` · ${interpolate(t.revenueCat.asOf, { date: format.date(figures.Date) })}` : null}
      </span>
    </div>
  )
}
