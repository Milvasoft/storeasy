import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Badge, StoreTag } from '@/components/ui/Badge'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { Callout } from '@/components/ui/Feedback'
import { ScreenState } from '@/components/ui/ScreenState'
import { Select } from '@/components/ui/Select'
import { Button, CardSkeleton, Field, Input } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { ConnectionStatus, OrgPermission, StoreKind } from '@/lib/api/types'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { connectionStatusLabel } from '@/lib/jobs/labels'
import { showToast } from '@/lib/toast/toast'
import { MetricFeedStatus } from '@/features/store-metrics/types'
import { dashboardApi, dashboardKeys, useRevenueSources } from './api'
import { useDashboardText, type DashboardDictionary } from './i18n'
import { revenueFeedStatusView } from './labels'
import type { RevenueCatConnectionDto, RevenueCatProjectDto, RevenueFeedDto, RevenueSourcesDto } from './types'

// Where the dashboard's revenue comes from: the reporting currency, each store connection's sales reports (the App Store
// vendor number, the Play reports bucket, Microsoft's missing revenue API) and the optional RevenueCat keys. Every change
// here is a storeasy setting; nothing is written to a store or to RevenueCat.

function VendorNumberForm({ feed, organizationId, canManage }: { feed: RevenueFeedDto; organizationId: number; canManage: boolean }) {
  const t = useDashboardText()
  const { t: base } = useI18n()
  const queryClient = useQueryClient()
  const [value, setValue] = useState(feed.VendorNumber ?? '')
  const [error, setError] = useState<string | null>(null)
  const save = useMutation({
    mutationFn: () => dashboardApi.setVendorNumber(organizationId, feed.ConnectionId, value),
    meta: { silentError: true },
    onSuccess: (stored) => {
      setError(null)
      setValue(stored ?? '')
      showToast(stored ? t.sources.vendorSaved : t.sources.vendorCleared, 'success')
      void queryClient.invalidateQueries({ queryKey: dashboardKeys.all })
    },
    onError: (failure) => setError(apiErrorMessage(failure, base.common.error)),
  })

  if (!canManage) {
    return feed.VendorNumber ? (
      <span className="mono text-xs text-fg2">{feed.VendorNumber}</span>
    ) : (
      <span className="text-xs text-fg3">{t.sources.vendorNoPermission}</span>
    )
  }

  const submit = (event: FormEvent) => {
    event.preventDefault()
    save.mutate()
  }

  return (
    <form className="grid gap-2" onSubmit={submit}>
      <Field label={t.sources.vendorNumber} hint={t.sources.vendorHint} error={error ?? undefined}>
        <div className="flex flex-wrap gap-2">
          <Input
            mono
            inputMode="numeric"
            className="w-[200px]"
            value={value}
            placeholder={t.sources.vendorPlaceholder}
            aria-label={t.sources.vendorNumber}
            onChange={(event) => setValue(event.target.value)}
          />
          <Button type="submit" loading={save.isPending} disabled={(feed.VendorNumber ?? '') === value.trim()}>
            {t.sources.save}
          </Button>
        </div>
      </Field>
    </form>
  )
}

function feedHint(feed: RevenueFeedDto, t: DashboardDictionary): string | null {
  if (!feed.Supported) {
    return t.sources.microsoft
  }
  if (feed.Store === StoreKind.Apple) {
    return feed.Status === MetricFeedStatus.AccessDenied ? t.sources.appleAccessDenied : null
  }
  if (feed.Status === MetricFeedStatus.AccessDenied) {
    return t.sources.playAccessDenied
  }
  return feed.ReportBucket ? interpolate(t.sources.playBucket, { bucket: feed.ReportBucket }) : t.sources.playNoBucket
}

function FeedRow({ feed, organizationId, canManage }: { feed: RevenueFeedDto; organizationId: number; canManage: boolean }) {
  const t = useDashboardText()
  const format = useFormat()
  const status = revenueFeedStatusView(feed.Status, t)
  const hint = feedHint(feed, t)
  const warn = feed.Status === MetricFeedStatus.AccessDenied || feed.Status === MetricFeedStatus.Failed
  return (
    <li className="grid gap-2 border-b border-border py-3 last:border-b-0">
      <div className="flex flex-wrap items-center gap-2">
        <StoreTag store={feed.Store} connectionId={feed.ConnectionId} small />
        <span className="text-xs text-fg3">{feed.ConnectionName}</span>
        {feed.Supported ? (
          <Badge small tone={status.tone}>
            {status.label}
          </Badge>
        ) : null}
        {feed.Supported ? (
          <span className="ml-auto text-xs text-fg3">
            {feed.LatestDataDate ? interpolate(t.sources.lastRead, { date: format.date(feed.LatestDataDate) }) : t.sources.neverRead}
          </span>
        ) : null}
      </div>
      {hint ? (
        warn ? (
          <Callout tone="warning">
            {hint}
            {feed.LastError ? <span className="mono mt-1 block text-xs text-fg3">{feed.LastError}</span> : null}
          </Callout>
        ) : (
          <p className="m-0 text-xs text-fg2">{hint}</p>
        )
      ) : feed.LastError ? (
        <span className="mono text-xs text-fg3">{feed.LastError}</span>
      ) : null}
      {feed.SubscriptionError ? (
        <Callout tone="warning">
          {t.sources.subscriptionsFailed}
          <span className="mono mt-1 block text-xs text-fg3">{feed.SubscriptionError}</span>
        </Callout>
      ) : feed.SubscriptionLatestDate ? (
        <span className="text-xs text-fg3">
          {interpolate(t.sources.subscriptionsRead, { date: format.date(feed.SubscriptionLatestDate) })}
        </span>
      ) : null}
      {feed.Store === StoreKind.Apple ? <VendorNumberForm feed={feed} organizationId={organizationId} canManage={canManage} /> : null}
    </li>
  )
}

function CurrencyPicker({
  sources,
  organizationId,
  canManage,
}: {
  sources: RevenueSourcesDto
  organizationId: number
  canManage: boolean
}) {
  const t = useDashboardText()
  const { t: base } = useI18n()
  const format = useFormat()
  const queryClient = useQueryClient()
  const save = useMutation({
    mutationFn: (currency: string) => dashboardApi.setCurrency(organizationId, currency),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(t.sources.currencySaved, 'success')
      void queryClient.invalidateQueries({ queryKey: dashboardKeys.all })
    },
    onError: (failure) => showToast(apiErrorMessage(failure, base.common.error), 'error'),
  })
  return (
    <div className="grid gap-1">
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-[13px] font-medium">{t.sources.currency}</span>
        <Select<string>
          className="w-[140px]"
          aria-label={t.sources.currency}
          value={sources.ReportingCurrency}
          disabled={!canManage || save.isPending}
          options={sources.ReportingCurrencies.map((currency) => ({ value: currency, label: currency }))}
          onChange={(currency) => save.mutate(currency)}
        />
        <span className="text-xs text-fg3">
          {sources.RatesDate ? interpolate(t.sources.ratesDate, { date: format.date(sources.RatesDate) }) : t.sources.noRates}
        </span>
      </div>
      <span className="text-xs text-fg3">{canManage ? t.sources.currencyHint : t.sources.currencyNoPermission}</span>
    </div>
  )
}

/** Adds a RevenueCat key, or changes the name or the key of an existing one (an empty key keeps it). */
function RevenueCatKeyForm({
  organizationId,
  connection,
  onDone,
  onCancel,
}: {
  organizationId: number
  connection?: RevenueCatConnectionDto
  onDone: () => void
  onCancel?: () => void
}) {
  const t = useDashboardText()
  const { t: base } = useI18n()
  const queryClient = useQueryClient()
  const [name, setName] = useState(connection?.Name ?? '')
  const [key, setKey] = useState('')
  const [error, setError] = useState<string | null>(null)
  const renamed = connection != null && name.trim() !== '' && name.trim() !== connection.Name
  const save = useMutation({
    mutationFn: () => dashboardApi.saveRevenueCat(organizationId, { connectionId: connection?.Id, name: name.trim(), key: key.trim() }),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(key.trim() ? t.revenueCatSource.saved : t.revenueCatSource.renamed, 'success')
      setName('')
      setKey('')
      setError(null)
      onDone()
      void queryClient.invalidateQueries({ queryKey: dashboardKeys.all })
    },
    onError: (failure) => setError(apiErrorMessage(failure, base.common.error)),
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    save.mutate()
  }

  return (
    <form className="grid gap-3" onSubmit={submit}>
      <div className="grid gap-3 md:grid-cols-2">
        <Field label={t.revenueCatSource.name} optional={!connection}>
          <Input
            maxLength={100}
            value={name}
            placeholder={t.revenueCatSource.namePlaceholder}
            data-tour="dashboard-revenuecat-name"
            onChange={(event) => setName(event.target.value)}
          />
        </Field>
        <Field label={t.revenueCatSource.key}>
          <Input
            mono
            type="password"
            autoComplete="off"
            value={key}
            placeholder={connection ? t.revenueCatSource.keyKept : t.revenueCatSource.keyPlaceholder}
            data-tour="dashboard-revenuecat-key"
            onChange={(event) => setKey(event.target.value)}
          />
        </Field>
      </div>
      {error ? (
        <span role="alert" className="text-xs text-danger">
          {error}
        </span>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={save.isPending} disabled={!key.trim() && !renamed} data-tour="dashboard-revenuecat-save">
          {key.trim() || !connection ? t.revenueCatSource.save : t.sources.save}
        </Button>
        {onCancel ? (
          <Button variant="ghost" onClick={onCancel}>
            {base.common.cancel}
          </Button>
        ) : null}
      </div>
    </form>
  )
}

function RevenueCatConnectionRow({
  connection,
  links,
  organizationId,
  canManage,
  appName,
  editing,
  onEdit,
  onDone,
}: {
  connection: RevenueCatConnectionDto
  links: RevenueCatProjectDto[]
  organizationId: number
  canManage: boolean
  appName: (appId: number | null) => string
  editing: boolean
  onEdit: () => void
  onDone: () => void
}) {
  const t = useDashboardText()
  const { t: base } = useI18n()
  const format = useFormat()
  const confirm = useConfirm()
  const queryClient = useQueryClient()
  const remove = useMutation({
    mutationFn: () => dashboardApi.removeRevenueCat(organizationId, connection.Id),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(t.revenueCatSource.removed, 'success')
      void queryClient.invalidateQueries({ queryKey: dashboardKeys.all })
    },
    onError: (failure) => showToast(apiErrorMessage(failure, base.common.error), 'error'),
  })

  const askRemove = async () => {
    const ok = await confirm({
      title: t.revenueCatSource.removeTitle,
      message: interpolate(t.revenueCatSource.removeBody, { name: connection.Name }),
      confirmLabel: t.revenueCatSource.remove,
      danger: true,
    })
    if (ok) {
      remove.mutate()
    }
  }

  return (
    <li className="grid gap-2 border-b border-border py-3 last:border-b-0" aria-label={connection.Name}>
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-[13px] font-medium">{connection.Name}</span>
        <span className="mono text-xs text-fg2">
          {interpolate(t.revenueCatSource.fingerprint, { fingerprint: connection.Fingerprint })}
        </span>
        <Badge small tone={connection.Status === ConnectionStatus.Verified ? 'success' : 'warning'}>
          {connectionStatusLabel(connection.Status, base)}
        </Badge>
        {connection.LastVerifiedDate ? (
          <span className="text-xs text-fg3">
            {interpolate(t.revenueCatSource.verified, { time: format.relative(connection.LastVerifiedDate) })}
          </span>
        ) : null}
        {canManage ? (
          <span className="ml-auto flex gap-1">
            <Button
              size="sm"
              variant="ghost"
              aria-label={interpolate(t.revenueCatSource.changeLabel, { name: connection.Name })}
              aria-expanded={editing}
              onClick={onEdit}
            >
              {t.revenueCatSource.change}
            </Button>
            <Button
              size="sm"
              variant="ghost"
              aria-label={interpolate(t.revenueCatSource.removeLabel, { name: connection.Name })}
              loading={remove.isPending}
              onClick={() => void askRemove()}
            >
              {t.revenueCatSource.remove}
            </Button>
          </span>
        ) : null}
      </div>
      {connection.LastVerifyError ? (
        <Callout tone="warning">
          {t.revenueCatSource.failing}
          <span className="mono mt-1 block text-xs text-fg3">{connection.LastVerifyError}</span>
        </Callout>
      ) : null}
      {links.length === 0 ? (
        <span className="text-xs text-fg3">{t.revenueCatSource.noLinks}</span>
      ) : (
        <ul className="m-0 grid list-none gap-1 p-0" aria-label={t.revenueCatSource.links}>
          {links.map((link) => (
            <li key={`${link.AppId}-${link.Id}`} className="text-xs text-fg2">
              {interpolate(t.revenueCatSource.linkedTo, { project: link.Name || link.Id, app: appName(link.AppId) })}
              {link.SyncError ? <span className="mono ml-2 text-danger">{link.SyncError}</span> : null}
            </li>
          ))}
        </ul>
      )}
      {editing ? <RevenueCatKeyForm organizationId={organizationId} connection={connection} onDone={onDone} onCancel={onDone} /> : null}
    </li>
  )
}

function RevenueCatSource({
  sources,
  organizationId,
  canManage,
  appName,
}: {
  sources: RevenueSourcesDto
  organizationId: number
  canManage: boolean
  appName: (appId: number | null) => string
}) {
  const t = useDashboardText()
  // The one open form: a new key, or the connection being changed.
  const [open, setOpen] = useState<number | 'new' | null>(null)
  const connections = sources.RevenueCatConnections

  return (
    <div className="grid gap-3 border-t border-border pt-3">
      <div className="flex flex-wrap items-start gap-2">
        <div className="grid min-w-0 flex-1 gap-1">
          <h3 className="h3 m-0">{t.revenueCatSource.title}</h3>
          <p className="m-0 text-xs text-fg2">{t.revenueCatSource.hint}</p>
        </div>
        {canManage && connections.length > 0 && open !== 'new' ? (
          <Button size="sm" data-tour="dashboard-revenuecat-add" onClick={() => setOpen('new')}>
            {t.revenueCatSource.add}
          </Button>
        ) : null}
      </div>
      {connections.length > 0 ? (
        <ul className="m-0 grid list-none p-0">
          {connections.map((connection) => (
            <RevenueCatConnectionRow
              key={connection.Id}
              connection={connection}
              links={sources.RevenueCatLinks.filter((link) => link.ConnectionId === connection.Id)}
              organizationId={organizationId}
              canManage={canManage}
              appName={appName}
              editing={open === connection.Id}
              onEdit={() => setOpen(open === connection.Id ? null : connection.Id)}
              onDone={() => setOpen(null)}
            />
          ))}
        </ul>
      ) : null}
      {!canManage ? (
        <span className="text-xs text-fg3">{t.revenueCatSource.noPermission}</span>
      ) : connections.length === 0 || open === 'new' ? (
        <RevenueCatKeyForm
          organizationId={organizationId}
          onDone={() => setOpen(null)}
          onCancel={connections.length > 0 ? () => setOpen(null) : undefined}
        />
      ) : null}
    </div>
  )
}

/** The revenue sources card of the dashboard. */
export function RevenueSources({
  organizationId,
  can,
  appName,
}: {
  organizationId: number
  can: (permission: OrgPermission) => boolean
  appName: (appId: number | null) => string
}) {
  const t = useDashboardText()
  const sources = useRevenueSources(organizationId)
  const canManage = can(OrgPermission.ManageConnections)

  return (
    <section id="revenue-sources" className="card" aria-label={t.sources.title}>
      <div className="card-h">
        <h2 className="h3">{t.sources.title}</h2>
      </div>
      <div className="card-b grid gap-3">
        {sources.isLoading ? (
          <CardSkeleton count={1} />
        ) : sources.isError || !sources.data ? (
          <ScreenState error={sources.error} onRetry={() => void sources.refetch()} />
        ) : (
          <>
            <CurrencyPicker sources={sources.data} organizationId={organizationId} canManage={can(OrgPermission.ManageOrganization)} />
            {sources.data.Feeds.length === 0 ? (
              <p className="m-0 text-xs text-fg3">{t.sources.noFeeds}</p>
            ) : (
              <ul className="m-0 grid list-none p-0">
                {sources.data.Feeds.map((feed) => (
                  <FeedRow key={feed.ConnectionId} feed={feed} organizationId={organizationId} canManage={canManage} />
                ))}
              </ul>
            )}
            <RevenueCatSource sources={sources.data} organizationId={organizationId} canManage={canManage} appName={appName} />
          </>
        )}
      </div>
    </section>
  )
}
