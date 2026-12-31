import { TrendingDown, TrendingUp } from 'lucide-react'
import { DateRangePicker, type DateRange } from '@/components/ui/DatePicker'
import { useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { cn } from '@/lib/utils/cn'
import { addDays, todayDateOnly } from '@/lib/utils/date'
import { useStoreMetricsText } from './i18n'
import { formatChange, formatPercent } from './labels'
import type { MetricRange } from './types'

// The period picker and the change badge, shared by the store performance screens and the dashboard.

export const PRESET_DAYS = [7, 30, 90] as const

export type RangeChoice = { days: number } | { custom: DateRange }

export function toRange(choice: RangeChoice): MetricRange {
  return 'days' in choice ? { Days: choice.days } : { From: choice.custom.from, To: choice.custom.to }
}

/** 7 / 30 / 90 days, or a custom period (ending at the latest yesterday). */
export function RangePicker({ value, onChange }: { value: RangeChoice; onChange: (value: RangeChoice) => void }) {
  const t = useStoreMetricsText()
  return (
    <div className="toolbar !mb-0" role="group" aria-label={t.range.label}>
      {PRESET_DAYS.map((days) => (
        <button
          key={days}
          type="button"
          className={cn('chip', 'days' in value && value.days === days && 'on')}
          aria-pressed={'days' in value && value.days === days}
          onClick={() => onChange({ days })}
        >
          {interpolate(t.range.days, { days })}
        </button>
      ))}
      <DateRangePicker
        label={t.range.customLabel}
        value={'custom' in value ? value.custom : null}
        max={addDays(todayDateOnly(), -1)}
        onChange={(range) => onChange(range ? { custom: range } : { days: 30 })}
      />
    </div>
  )
}

export function ChangeBadge({ change }: { change: number | null | undefined }) {
  const t = useStoreMetricsText()
  const { lang } = useI18n()
  const text = formatChange(change, lang)
  if (text == null || change == null) {
    return <span className="text-xs text-fg3">{t.change.none}</span>
  }
  const up = change > 0
  const label =
    change === 0 ? t.change.flat : interpolate(up ? t.change.up : t.change.down, { value: formatPercent(Math.abs(change), lang) })
  return (
    <span
      className={cn('inline-flex items-center gap-1 text-xs tabular-nums', up ? 'text-success' : change < 0 ? 'text-danger' : 'text-fg3')}
      title={label}
    >
      {up ? <TrendingUp className="h-3.5 w-3.5" aria-hidden /> : change < 0 ? <TrendingDown className="h-3.5 w-3.5" aria-hidden /> : null}
      <span aria-hidden>{text}</span>
      <span className="sr-only">{label}</span>
    </span>
  )
}
