import type { ReactNode } from 'react'
import { ExternalLink } from 'lucide-react'
import { Badge } from '@/components/ui/Badge'
import { Callout } from '@/components/ui/Feedback'
import { Progress } from '@/components/ui/Progress'
import { useFormat } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { useEas } from './i18n/useEas'
import { platformLabel, usageStateLabel, usageTone } from './rules'
import { EasUsageState, EasUsageUnit, type EasPreflightDto, type EasPreflightFindingDto, type EasUsageDto } from './types'

// What storeasy checks before an EAS build (docs/eas-builds.md): the builds included in the Expo plan, and for iOS the
// capabilities and signing files.

export function ExternalAnchor({ href, children }: { href: string; children: ReactNode }) {
  return (
    <a href={href} target="_blank" rel="noopener noreferrer" className="inline-flex items-center gap-1 underline underline-offset-2">
      {children}
      <ExternalLink aria-hidden className="size-3.5" />
    </a>
  )
}

/** The builds used and included in this billing period of the Expo account. */
export function UsageSummary({ usage }: { usage: EasUsageDto }) {
  const t = useEas()
  const format = useFormat()
  const money = (cents: number) => `$${format.number(cents / 100, 2)}`
  const amount = (value: number) => (usage.Unit === EasUsageUnit.CreditCents ? money(value) : format.number(value, 2))
  const known = usage.Used != null && usage.Limit != null
  const tone = usage.State === EasUsageState.UsedUp ? 'dng' : usage.State === EasUsageState.AlmostUsedUp ? 'warn' : 'ok'
  const details = [
    ...usage.Platforms.map((row) =>
      interpolate(t.usage.platform, {
        platform: platformLabel(row.Platform, t),
        used: format.number(row.Used, 2),
        limit: format.number(row.Limit, 2),
      }),
    ),
    usage.PendingBuilds > 0 ? interpolate(t.usage.pending, { count: usage.PendingBuilds }) : '',
    usage.OverageCostCents > 0 ? interpolate(t.usage.overage, { cost: money(usage.OverageCostCents) }) : '',
    usage.ResetDate ? interpolate(t.usage.resets, { date: format.date(usage.ResetDate) }) : '',
  ].filter(Boolean)

  return (
    <section aria-label={t.usage.title} className="grid gap-1.5">
      <p className="flex flex-wrap items-center gap-2">
        <b>{t.usage.title}</b>
        <Badge small tone={usageTone(usage.State)}>
          {usageStateLabel(usage.State, t)}
        </Badge>
        {usage.AccountName ? (
          <span className="text-fg3">{[`@${usage.AccountName}`, usage.PlanName].filter(Boolean).join(', ')}</span>
        ) : null}
      </p>
      {known ? (
        <>
          <Progress small label={t.usage.title} value={usage.Percent ?? 0} tone={tone} />
          <p>
            {interpolate(usage.Unit === EasUsageUnit.CreditCents ? t.usage.credit : t.usage.builds, {
              used: amount(usage.Used ?? 0),
              limit: amount(usage.Limit ?? 0),
              percent: usage.Percent ?? 0,
            })}
          </p>
        </>
      ) : (
        <p className="text-fg2">{usage.Note ?? t.usage.unread}</p>
      )}
      {details.length > 0 ? <p className="text-fg3">{details.join(' · ')}</p> : null}
      {usage.BillingUrl ? (
        <p>
          <ExternalAnchor href={usage.BillingUrl}>{t.usage.billing}</ExternalAnchor>
        </p>
      ) : null}
    </section>
  )
}

function Findings({ findings }: { findings: EasPreflightFindingDto[] }) {
  const t = useEas()

  return (
    <ul className="grid list-none gap-2 p-0">
      {findings.map((finding) => (
        <li key={`${finding.Code} ${finding.BundleId ?? ''} ${finding.Message}`}>
          <span className="block font-medium text-fg">{finding.Message}</span>
          <span className="block">{finding.Fix}</span>
          {finding.Url ? (
            <ExternalAnchor href={finding.Url}>
              {finding.Url.startsWith('https://developer.apple.com/') ? t.preflight.openApple : t.preflight.openExpo}
            </ExternalAnchor>
          ) : null}
        </li>
      ))}
    </ul>
  )
}

/** The iOS check: certain problems first, then what could not be told or needs attention soon. */
export function PreflightSummary({ preflight }: { preflight: EasPreflightDto }) {
  const t = useEas()
  const blocking = preflight.Findings.filter((finding) => finding.Blocking)
  const warnings = preflight.Findings.filter((finding) => !finding.Blocking)

  if (!preflight.Checked) {
    return <p className="text-fg3">{t.preflight.notNeeded}</p>
  }

  return (
    <section aria-label={t.preflight.title} className="grid gap-2">
      {blocking.length > 0 ? (
        <Callout tone="danger" title={t.preflight.blocking}>
          <Findings findings={blocking} />
        </Callout>
      ) : null}
      {warnings.length > 0 ? (
        <Callout tone="warning" title={t.preflight.warnings}>
          <Findings findings={warnings} />
        </Callout>
      ) : null}
      {preflight.Findings.length === 0 ? <Callout tone="success">{t.preflight.passed}</Callout> : null}
    </section>
  )
}
