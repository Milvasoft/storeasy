import type { ReactNode } from 'react'
import { cn } from '@/lib/utils/cn'
import { InfoTip } from './InfoTip'

/** Figures side by side in one card, instead of a card for each number. The columns come from className. */
export function StatGrid({ className, children }: { className?: string; children: ReactNode }) {
  return <div className={cn('grid gap-x-6 gap-y-5', className ?? 'grid-cols-2 lg:grid-cols-4')}>{children}</div>
}

/**
 * One figure: its label with what it means and where it comes from in the "i", the value, then the change or a state that
 * must stay visible. `region` names it as a landmark of its own, for the page's main figures.
 */
export function Stat({
  label,
  value,
  info,
  region,
  children,
}: {
  label: string
  value: ReactNode
  info?: string
  region?: boolean
  children?: ReactNode
}) {
  const Tag = region ? 'section' : 'div'
  return (
    <Tag className="grid min-w-0 content-start justify-items-start gap-0.5" aria-label={region ? label : undefined}>
      <span className="flex items-center gap-1.5 text-xs text-fg2">
        {info ? <InfoTip text={info} /> : null}
        <span>{label}</span>
      </span>
      <b className="max-w-full break-words text-[20px] font-semibold leading-7 tabular-nums">{value}</b>
      {children}
    </Tag>
  )
}
