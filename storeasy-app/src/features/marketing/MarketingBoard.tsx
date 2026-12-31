import { useState } from 'react'
import { InfoTip } from '@/components/ui/InfoTip'
import type { DateOnly } from '@/lib/api/types'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { cn } from '@/lib/utils/cn'
import { MetricChart } from '@/features/store-metrics/MetricChart'
import { ChangeBadge } from '@/features/store-metrics/RangeControls'
import { useMarketingText } from './i18n'
import { dailyPoints, firstWithSource, formatDaily, type DailyMetric } from './labels'
import type { MarketingDayDto, MarketingFiguresDto } from './types'

// Whole class names, so Tailwind finds them.
const COLUMNS: Record<number, string> = {
  1: 'grid-cols-1',
  2: 'grid-cols-2',
  3: 'grid-cols-2 lg:grid-cols-3',
  4: 'grid-cols-2 lg:grid-cols-4',
  5: 'grid-cols-2 lg:grid-cols-5',
}

/** The figures of a period and the days of the picked one: a figure is also the choice of what the chart draws. */
export function MarketingBoard({
  metrics,
  figures,
  daily,
  currency,
  from,
  to,
  compact,
}: {
  metrics: DailyMetric[]
  figures: MarketingFiguresDto
  daily: MarketingDayDto[]
  currency: string
  from: DateOnly
  to: DateOnly
  // In a drawer: smaller figures, so a long amount fits its tile.
  compact?: boolean
}) {
  const t = useMarketingText()
  const { lang } = useI18n()
  const format = useFormat()
  const [picked, setPicked] = useState<DailyMetric | null>(null)
  const metric = picked && metrics.includes(picked) ? picked : firstWithSource(metrics, figures)
  const points = dailyPoints(daily, metric)

  return (
    <section className="card" aria-label={t.chart.title}>
      <div className={cn('grid gap-1.5 p-1.5', COLUMNS[metrics.length])} role="group" aria-label={t.chart.pick}>
        {metrics.map((item, index) => {
          const figure = figures[item]
          const value = formatDaily(item, figure.Value, currency, lang)
          return (
            <div
              key={item}
              className={cn(
                'relative grid content-start gap-1 rounded-[10px] p-3 transition-colors duration-150 sm:p-3.5',
                metric === item ? 'bg-accent/10' : 'hover:bg-bg2',
                // An odd last tile fills its row on a phone.
                metrics.length > 1 && metrics.length % 2 === 1 && index === metrics.length - 1 && 'max-lg:col-span-2',
              )}
            >
              <span className="flex items-center gap-1.5 text-xs text-fg2">
                <span className="relative z-10 inline-flex">
                  <InfoTip text={interpolate(t.metricInfo[item], { currency })} />
                </span>
                {t.metric[item]}
              </span>
              <b className={cn('break-words tabular-nums', 'font-semibold', compact ? 'text-lg' : 'text-[20px] leading-7')}>{value}</b>
              {figure.Value == null ? (
                <span className="text-xs text-fg3">{t.noSource[item]}</span>
              ) : (
                <span className="flex flex-wrap items-center gap-x-2 gap-y-0.5">
                  <ChangeBadge change={figure.Change} />
                  {figure.Previous != null ? (
                    <span className="text-xs tabular-nums text-fg3">
                      {interpolate(t.previous, { value: formatDaily(item, figure.Previous, currency, lang) })}
                    </span>
                  ) : null}
                </span>
              )}
              <button
                type="button"
                className="absolute inset-0 rounded-[10px]"
                aria-pressed={metric === item}
                aria-label={`${t.metric[item]}: ${value}`}
                onClick={() => setPicked(item)}
              />
            </div>
          )
        })}
      </div>
      <div className="card-b">
        {points.some((point) => point.value) ? (
          <MetricChart
            points={points}
            label={interpolate(t.chart.label, { metric: t.metric[metric], from: format.date(from), to: format.date(to) })}
            formatValue={(value) => formatDaily(metric, value, currency, lang)}
            formatDate={(date: DateOnly) => format.date(date)}
          />
        ) : (
          <p className="m-0 py-6 text-center text-[13px] text-fg2">{t.chart.empty}</p>
        )}
      </div>
    </section>
  )
}
