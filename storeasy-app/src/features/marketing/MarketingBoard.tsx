import { useState } from 'react'
import { InfoTip } from '@/components/ui/InfoTip'
import type { DateOnly } from '@/lib/api/types'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { cn } from '@/lib/utils/cn'
import { MetricChart } from '@/features/store-metrics/MetricChart'
import { ChangeBadge } from '@/features/store-metrics/RangeControls'
import { useMarketingText } from './i18n'
import { DAILY_METRICS, dailyPoints, formatDaily, metricsWithSource, type DailyMetric } from './labels'
import type { MarketingDayDto, MarketingFiguresDto } from './types'

/** The four figures of a period and the days of the picked one: a figure is also the choice of what the chart draws. */
export function MarketingBoard({
  figures,
  daily,
  currency,
  from,
  to,
  compact,
}: {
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
  const metric = picked ?? metricsWithSource(figures)[0] ?? 'Visits'
  const points = dailyPoints(daily, metric)

  return (
    <section className="card" aria-label={t.chart.title}>
      <div className="grid grid-cols-2 gap-1.5 p-1.5 lg:grid-cols-4" role="group" aria-label={t.chart.pick}>
        {DAILY_METRICS.map((item) => {
          const figure = figures[item]
          const value = formatDaily(item, figure.Value, currency, lang)
          return (
            <div
              key={item}
              className={cn(
                'relative grid content-start gap-1 rounded-[10px] p-3 transition-colors duration-150 sm:p-3.5',
                metric === item ? 'bg-accent/10' : 'bg-bg2/70 hover:bg-bg2',
              )}
            >
              <span className="flex items-center gap-1.5 text-xs text-fg2">
                <span className="relative z-10 inline-flex">
                  <InfoTip text={interpolate(t.metricInfo[item], { currency })} />
                </span>
                {t.metric[item]}
              </span>
              <b className={cn('break-words tabular-nums', compact ? 'text-lg' : 'text-xl sm:text-2xl')}>{value}</b>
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
