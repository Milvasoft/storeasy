import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { AlertTriangle, LayoutDashboard, RefreshCw } from 'lucide-react'
import { Badge, StoreTag } from '@/components/ui/Badge'
import { Callout } from '@/components/ui/Feedback'
import { ScreenState } from '@/components/ui/ScreenState'
import { Select } from '@/components/ui/Select'
import { Button, CardSkeleton, EmptyState, PageHeader } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { OrgPermission, StoreJobKind, type DateOnly } from '@/lib/api/types'
import { versionStateView } from '@/lib/apps/versionState'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { jobKindLabel } from '@/lib/jobs/labels'
import { useCurrentOrganization, useOrganization } from '@/lib/org/OrganizationContext'
import { showToast } from '@/lib/toast/toast'
import { cn } from '@/lib/utils/cn'
import { useLiveRefresh } from '@/features/notifications/live'
import { MetricChart } from '@/features/store-metrics/MetricChart'
import { ChangeBadge, RangePicker, toRange, type RangeChoice } from '@/features/store-metrics/RangeControls'
import { dashboardApi, dashboardKeys, useDashboard } from './api'
import { useDashboardText, type DashboardDictionary } from './i18n'
import { formatCount, formatMoney, formatRating, formatShare } from './labels'
import { RevenueCatFigures } from './RevenueCatFigures'
import { RevenueSources } from './RevenueSources'
import { SubscriptionsCard } from './SubscriptionFigures'
import type { AttentionItemDto, DashboardAppDto, DashboardDto, DashboardFigureDto } from './types'

// The organization dashboard, the home screen: revenue from the store sales reports, downloads and conversion from store
// performance, ratings and reviews, RevenueCat figures apart (never added to the store revenue), each app's numbers and
// release state, and what needs attention. Everything is read from storeasy's own rows.

const LIVE_TYPES = ['job.succeeded', 'job.failed'] as const

type ChartMetric = 'revenue' | 'downloads'

function KpiTile({
  label,
  value,
  figure,
  source,
  hint,
}: {
  label: string
  value: string
  figure?: DashboardFigureDto
  source: string
  hint?: string
}) {
  return (
    <section className="card" aria-label={label}>
      <div className="card-b grid gap-1">
        <span className="text-xs text-fg2" title={hint}>
          {label}
        </span>
        <b className="text-2xl tabular-nums">{value}</b>
        {figure ? figure.Value != null ? <ChangeBadge change={figure.Change} /> : <span className="text-xs text-fg3">-</span> : null}
        <span className="text-xs text-fg3">{source}</span>
      </div>
    </section>
  )
}

function KpiTiles({ data }: { data: DashboardDto }) {
  const t = useDashboardText()
  const { lang } = useI18n()
  const revenue = data.HasRevenueSource ? formatMoney(data.Revenue.Value ?? 0, data.Currency, lang) : '-'
  return (
    <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
      <KpiTile
        label={t.kpi.revenue}
        value={revenue}
        figure={data.HasRevenueSource ? data.Revenue : undefined}
        source={data.HasRevenueSource ? t.source.stores : t.kpi.noRevenueSource}
        hint={interpolate(t.kpi.revenueHint, { currency: data.Currency })}
      />
      <KpiTile label={t.kpi.units} value={formatCount(data.Units.Value, lang)} figure={data.Units} source={t.source.stores} />
      <KpiTile
        label={t.kpi.downloads}
        value={formatCount(data.Downloads.Value, lang)}
        figure={data.Downloads}
        source={t.source.storeMetrics}
      />
      <KpiTile
        label={t.kpi.pageViews}
        value={formatCount(data.PageViews.Value, lang)}
        figure={data.PageViews}
        source={t.source.storeMetrics}
      />
      <KpiTile
        label={t.kpi.conversion}
        value={formatShare(data.Conversion.Value, lang)}
        figure={data.Conversion}
        source={t.source.storeMetrics}
      />
      <KpiTile
        label={t.kpi.rating}
        value={formatRating(data.AverageRating.Value, lang)}
        figure={data.AverageRating}
        source={t.source.reviews}
      />
      <KpiTile
        label={t.kpi.newReviews}
        value={formatCount(data.NewReviews.Value, lang)}
        figure={data.NewReviews}
        source={t.source.reviews}
      />
      <KpiTile
        label={t.kpi.activeSubscriptions}
        value={formatCount(data.RevenueCat ? data.RevenueCat.ActiveSubscriptions : data.Subscriptions?.ActiveSubscriptions, lang)}
        source={data.RevenueCat ? t.source.revenueCat : data.Subscriptions ? t.source.subscriptions : t.revenueCat.none}
      />
    </div>
  )
}

function DailyChart({ data }: { data: DashboardDto }) {
  const t = useDashboardText()
  const { lang } = useI18n()
  const format = useFormat()
  const [metric, setMetric] = useState<ChartMetric>('revenue')
  const [appId, setAppId] = useState<number>(0)
  const app = data.Apps.find((item) => item.AppId === appId) ?? null
  const points = data.Daily.map((day) => {
    const value =
      metric === 'revenue'
        ? app
          ? (day.RevenueByApp[String(app.AppId)] ?? 0)
          : day.Revenue
        : app
          ? (day.DownloadsByApp[String(app.AppId)] ?? 0)
          : day.Downloads
    return { date: day.Date, value }
  })
  const formatValue = (value: number) => (metric === 'revenue' ? formatMoney(value, data.Currency, lang) : formatCount(value, lang))
  const metricName = metric === 'revenue' ? t.chart.revenue : t.chart.downloads

  return (
    <section className="card" aria-label={t.chart.title}>
      <div className="card-h flex flex-wrap items-center gap-2">
        <h2 className="h3">{t.chart.title}</h2>
        <div className="toolbar ml-auto" role="group" aria-label={t.chart.pick}>
          {(['revenue', 'downloads'] as const).map((item) => (
            <button
              key={item}
              type="button"
              className={cn('chip', metric === item && 'on')}
              aria-pressed={metric === item}
              onClick={() => setMetric(item)}
            >
              {item === 'revenue' ? t.chart.revenue : t.chart.downloads}
            </button>
          ))}
        </div>
        {data.Apps.length > 1 ? (
          <Select<number>
            className="w-[200px]"
            aria-label={t.chart.app}
            value={appId}
            searchable
            options={[{ value: 0, label: t.chart.allApps }, ...data.Apps.map((item) => ({ value: item.AppId, label: item.Name }))]}
            onChange={setAppId}
          />
        ) : null}
      </div>
      <div className="card-b">
        {points.some((point) => point.value !== 0) ? (
          <MetricChart
            points={points}
            label={interpolate(t.chart.label, {
              metric: metricName,
              app: app?.Name ?? t.chart.allApps,
              from: format.date(data.From),
              to: format.date(data.To),
            })}
            formatValue={formatValue}
            formatDate={(date: DateOnly) => format.date(date)}
          />
        ) : (
          <p className="m-0 text-[13px] text-fg2">{t.chart.empty}</p>
        )}
      </div>
    </section>
  )
}

function ValueWithChange({ value, figure }: { value: string; figure: DashboardFigureDto }) {
  return (
    <span className="grid justify-items-end gap-0.5">
      <span className="tabular-nums">{value}</span>
      {figure.Value != null ? <ChangeBadge change={figure.Change} /> : null}
    </span>
  )
}

function AppsTable({ apps, currency, hasRevenue }: { apps: DashboardAppDto[]; currency: string; hasRevenue: boolean }) {
  const t = useDashboardText()
  const { t: base, lang } = useI18n()
  const format = useFormat()
  return (
    <section className="card" aria-label={t.apps.title}>
      <div className="card-h">
        <h2 className="h3">{t.apps.title}</h2>
      </div>
      <div className="tbl-w">
        <table className="tbl">
          <thead>
            <tr>
              <th scope="col">{t.apps.app}</th>
              <th scope="col" className="text-right">
                {t.apps.revenue}
              </th>
              <th scope="col" className="text-right">
                {t.apps.downloads}
              </th>
              <th scope="col" className="text-right">
                {t.apps.rating}
              </th>
              <th scope="col" className="text-right">
                {t.apps.newReviews}
              </th>
              <th scope="col">{t.apps.versions}</th>
              <th scope="col" className="text-right">
                {t.apps.rejections}
              </th>
              <th scope="col" className="text-right">
                {t.apps.lastRelease}
              </th>
            </tr>
          </thead>
          <tbody>
            {apps.map((app) => (
              <tr key={app.AppId}>
                <th scope="row" className="font-normal">
                  <Link
                    className="lnk"
                    to={`/apps/${app.AppId}/store-performance`}
                    aria-label={interpolate(t.apps.open, { app: app.Name })}
                  >
                    {app.Name}
                  </Link>
                </th>
                <td className="text-right">
                  <ValueWithChange value={hasRevenue ? formatMoney(app.Revenue.Value ?? 0, currency, lang) : '-'} figure={app.Revenue} />
                </td>
                <td className="text-right">
                  <ValueWithChange value={formatCount(app.Downloads.Value, lang)} figure={app.Downloads} />
                </td>
                <td className="text-right tabular-nums">{formatRating(app.AverageRating, lang)}</td>
                <td className="text-right tabular-nums">{formatCount(app.NewReviews, lang)}</td>
                <td>
                  {app.Versions.length === 0 ? (
                    <span className="text-xs text-fg3">{t.apps.noVersion}</span>
                  ) : (
                    <span className="flex flex-wrap gap-1">
                      {app.Versions.map((version) => {
                        const view = versionStateView(version.State, base)
                        return (
                          <span key={version.Store} className="inline-flex items-center gap-1">
                            <StoreTag store={version.Store} small codeOnly />
                            <Badge small tone={view.tone}>
                              {version.Version ? `${version.Version} ${view.label}` : view.label}
                            </Badge>
                          </span>
                        )
                      })}
                    </span>
                  )}
                </td>
                <td className="text-right tabular-nums">
                  {app.OpenRejections > 0 ? (
                    <Link className="lnk text-danger" to={`/apps/${app.AppId}/rejections`}>
                      {formatCount(app.OpenRejections, lang)}
                    </Link>
                  ) : (
                    '0'
                  )}
                </td>
                <td className="text-right text-xs text-fg2">{app.LastReleaseDate ? format.date(app.LastReleaseDate) : '-'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  )
}

function attentionText(
  item: AttentionItemDto,
  t: DashboardDictionary,
  base: ReturnType<typeof useI18n>['t'],
  date: (value: string) => string,
) {
  switch (item.Kind) {
    case 'credential':
      return {
        title: item.Title ?? t.attention.kind.credential,
        detail:
          item.Detail === 'rejected'
            ? t.attention.credentialRejected
            : interpolate(t.attention.credentialExpiring, { date: item.Date ? date(item.Date) : '-' }),
      }
    case 'job': {
      const kind = StoreJobKind[item.Title as keyof typeof StoreJobKind]
      return { title: jobKindLabel(kind, base), detail: item.Detail }
    }
    case 'package':
      return { title: interpolate(t.attention.packages, { count: item.Title ?? '0' }), detail: null }
    case 'compliance':
      return {
        title: item.Title ?? '',
        detail: [item.Detail, item.Date ? interpolate(t.attention.due, { date: date(item.Date) }) : null].filter(Boolean).join(' · '),
      }
    default:
      return { title: item.Title ?? t.attention.kind[item.Kind] ?? item.Kind, detail: item.Detail }
  }
}

function AttentionList({ items }: { items: AttentionItemDto[] }) {
  const t = useDashboardText()
  const { t: base } = useI18n()
  const format = useFormat()
  return (
    <section className="card" aria-label={t.attention.title}>
      <div className="card-h">
        <h2 className="h3">{t.attention.title}</h2>
      </div>
      {items.length === 0 ? (
        <div className="card-b text-[13px] text-fg2">{t.attention.empty}</div>
      ) : (
        <ul className="card-b m-0 grid max-h-[480px] list-none gap-0 overflow-y-auto p-0 px-4">
          {items.map((item, index) => {
            const text = attentionText(item, t, base, (value) => format.date(value))
            return (
              <li key={`${item.Kind}-${item.Link}-${index}`} className="flex items-start gap-2 border-b border-border py-2 last:border-b-0">
                <AlertTriangle
                  className={cn('mt-0.5 h-4 w-4 shrink-0', item.Severity === 'danger' ? 'text-danger' : 'text-warning')}
                  aria-hidden
                />
                <span className="grid min-w-0 gap-0.5">
                  <span className="flex flex-wrap items-center gap-2">
                    <Badge small tone={item.Severity === 'danger' ? 'danger' : 'warning'}>
                      {t.attention.kind[item.Kind] ?? item.Kind}
                    </Badge>
                    <Link className="lnk text-[13px]" to={item.Link}>
                      {text.title}
                    </Link>
                  </span>
                  {text.detail ? <span className="truncate text-xs text-fg3">{text.detail}</span> : null}
                </span>
                {item.Date && item.Kind !== 'compliance' && item.Kind !== 'credential' ? (
                  <span className="ml-auto shrink-0 text-xs text-fg3">{format.relative(item.Date)}</span>
                ) : null}
              </li>
            )
          })}
        </ul>
      )}
    </section>
  )
}

/** The organization dashboard (the home screen). */
export function DashboardPage() {
  const t = useDashboardText()
  const { t: base } = useI18n()
  const format = useFormat()
  const organization = useCurrentOrganization()
  const { can } = useOrganization()
  const queryClient = useQueryClient()
  const [range, setRange] = useState<RangeChoice>({ days: 30 })
  const dashboard = useDashboard(organization.Id, toRange(range))
  useLiveRefresh(LIVE_TYPES, dashboardKeys.all)
  const editor = can(OrgPermission.EditContent)
  const sync = useMutation({
    mutationFn: () => dashboardApi.sync(organization.Id),
    meta: { silentError: true },
    onSuccess: () => showToast(t.fetchStarted, 'success'),
    onError: (failure) => showToast(apiErrorMessage(failure, base.common.error), 'error'),
    onSettled: () => void queryClient.invalidateQueries({ queryKey: dashboardKeys.all }),
  })
  const data = dashboard.data
  const names = useMemo(() => new Map((data?.Apps ?? []).map((app) => [app.AppId, app.Name])), [data?.Apps])
  const appName = (appId: number | null) => (appId != null ? (names.get(appId) ?? `#${appId}`) : '-')

  return (
    <>
      <PageHeader
        title={t.title}
        subtitle={t.subtitle}
        actions={
          <Button
            loading={sync.isPending}
            disabled={!editor}
            title={!editor ? t.fetchNoPermission : undefined}
            onClick={() => sync.mutate()}
          >
            <RefreshCw aria-hidden />
            {sync.isPending ? t.fetching : t.fetchNow}
          </Button>
        }
      />
      <p className="mb-3 mt-0 text-xs text-fg3">{t.delayNote}</p>
      <div className="mb-3 flex flex-wrap items-center gap-2">
        <RangePicker value={range} onChange={setRange} />
      </div>

      {dashboard.isLoading ? (
        <CardSkeleton />
      ) : dashboard.isError || !data ? (
        <ScreenState error={dashboard.error} onRetry={() => void dashboard.refetch()} />
      ) : (
        <div className="grid gap-4">
          <p className="m-0 text-xs text-fg3">
            {interpolate(t.showing, {
              from: format.date(data.From),
              to: format.date(data.To),
              previousFrom: format.date(data.PreviousFrom),
              previousTo: format.date(data.PreviousTo),
            })}
          </p>
          {!data.HasRevenueSource ? <Callout tone="info">{t.notes.noSource}</Callout> : null}
          <KpiTiles data={data} />
          {data.RevenueEstimated ? <p className="m-0 text-xs text-fg3">{t.notes.estimated}</p> : null}
          {data.Unconverted.length > 0 ? (
            <p className="m-0 text-xs text-warning">{interpolate(t.notes.unconverted, { currencies: data.Unconverted.join(', ') })}</p>
          ) : null}
          {data.RevenueCat ? (
            <section className="card" aria-label={t.revenueCat.title}>
              <div className="card-h flex flex-wrap items-center gap-2">
                <h2 className="h3">{t.revenueCat.title}</h2>
                <span className="text-xs text-fg3">{t.revenueCat.apart}</span>
              </div>
              <div className="card-b">
                <RevenueCatFigures figures={data.RevenueCat} currency={data.Currency} />
              </div>
            </section>
          ) : null}
          {data.Subscriptions ? (
            <SubscriptionsCard
              figures={data.Subscriptions}
              currency={data.Currency}
              heading="h2"
              apps={data.Apps.flatMap((app) => (app.Subscriptions ? [{ id: app.AppId, name: app.Name, figures: app.Subscriptions }] : []))}
            />
          ) : null}
          <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,2fr)_minmax(0,1fr)]">
            <DailyChart data={data} />
            <AttentionList items={data.Attention} />
          </div>
          {data.Apps.length === 0 ? (
            <EmptyState
              icon={<LayoutDashboard aria-hidden />}
              title={t.apps.title}
              description={t.apps.empty}
              action={
                <Link className="btn" to="/apps">
                  {t.apps.addApp}
                </Link>
              }
            />
          ) : (
            <AppsTable apps={data.Apps} currency={data.Currency} hasRevenue={data.HasRevenueSource} />
          )}
        </div>
      )}

      <div className="mt-4">
        <RevenueSources organizationId={organization.Id} can={can} appName={appName} />
      </div>
    </>
  )
}
