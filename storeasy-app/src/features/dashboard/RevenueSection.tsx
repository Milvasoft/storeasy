import { useMemo } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Callout } from '@/components/ui/Feedback'
import { ScreenState } from '@/components/ui/ScreenState'
import { Select } from '@/components/ui/Select'
import { CardSkeleton } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { OrgPermission, type DateOnly, type StoreKind } from '@/lib/api/types'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { showToast } from '@/lib/toast/toast'
import type { WorkspaceContext } from '@/features/common/AppWorkspace'
import { MetricChart } from '@/features/store-metrics/MetricChart'
import { ChangeBadge } from '@/features/store-metrics/RangeControls'
import { useStoreMetricsText } from '@/features/store-metrics/i18n'
import { countryName } from '@/features/store-metrics/labels'
import { dashboardApi, dashboardKeys, useRevenue, useRevenueCatProjects, useRevenueSources } from './api'
import { useDashboardText } from './i18n'
import { formatCount, formatMoney, productTypeLabel } from './labels'
import { RevenueCatFigures } from './RevenueCatFigures'
import { SubscriptionsCard } from './SubscriptionFigures'
import type { DashboardRange, RevenueCatProjectDto, RevenueSliceDto } from './types'

// The Revenue section of an app's store performance tab: proceeds from the store sales reports (daily, by country, by
// product type) and, apart from them, the app's App Store subscriptions and its RevenueCat figures with the project link. Read only; the link is
// storeasy's own setting.

function SliceTable({
  title,
  rows,
  name,
  currency,
}: {
  title: string
  rows: RevenueSliceDto[]
  name: (row: RevenueSliceDto) => string
  currency: string
}) {
  const t = useDashboardText()
  const { lang } = useI18n()
  return (
    <section className="card" aria-label={title}>
      <div className="card-h">
        <h3 className="h3">{title}</h3>
      </div>
      {rows.length === 0 ? (
        <div className="card-b text-[13px] text-fg2">{t.revenue.empty}</div>
      ) : (
        <div className="tbl-w">
          <table className="tbl">
            <thead>
              <tr>
                <th scope="col">{t.revenue.name}</th>
                <th scope="col" className="text-right">
                  {t.revenue.proceeds}
                </th>
                <th scope="col" className="text-right">
                  {t.revenue.sales}
                </th>
                <th scope="col" className="text-right">
                  {t.revenue.units}
                </th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={row.Key}>
                  <th scope="row" className="font-normal">
                    {name(row)}
                  </th>
                  <td className="text-right tabular-nums">{formatMoney(row.Proceeds, currency, lang)}</td>
                  <td className="text-right tabular-nums">{formatMoney(row.Sales, currency, lang)}</td>
                  <td className="text-right tabular-nums">{formatCount(row.Units, lang)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}

// Two keys can reach the same project, so a project is picked together with its key.
const projectValue = (project: RevenueCatProjectDto) => `${project.ConnectionId}:${project.Id}`

const projectLabel = (project: RevenueCatProjectDto, withConnection: boolean) =>
  withConnection && project.ConnectionName ? `${project.Name || project.Id} (${project.ConnectionName})` : project.Name || project.Id

function ProjectLink({ context }: { context: WorkspaceContext }) {
  const t = useDashboardText()
  const { t: base } = useI18n()
  const queryClient = useQueryClient()
  const { app, organizationId, can } = context
  const sources = useRevenueSources(organizationId)
  const connections = sources.data?.RevenueCatConnections ?? []
  const connected = connections.length > 0
  const projects = useRevenueCatProjects(organizationId, connected)
  const canLink = can(OrgPermission.EditContent)
  const linked = (sources.data?.RevenueCatLinks ?? []).find((item) => item.AppId === app.Id)
  const current = linked ? projectValue(linked) : ''
  const link = useMutation({
    mutationFn: (value: string) => {
      const project = projects.data?.find((item) => projectValue(item) === value)
      return dashboardApi.linkProject(organizationId, app.Id, project?.Id ?? '', project?.ConnectionId)
    },
    meta: { silentError: true },
    onSuccess: (project) => {
      showToast(project ? t.project.saved : t.project.cleared, 'success')
      void queryClient.invalidateQueries({ queryKey: dashboardKeys.all })
    },
    onError: (failure) => showToast(apiErrorMessage(failure, base.common.error), 'error'),
  })

  if (sources.isLoading) {
    return null
  }
  if (!connected) {
    return <p className="m-0 text-xs text-fg3">{t.project.noConnection}</p>
  }
  const options = [
    { value: '', label: t.project.none },
    ...(projects.data ?? []).map((project) => ({ value: projectValue(project), label: projectLabel(project, connections.length > 1) })),
  ]
  if (linked && !options.some((option) => option.value === current)) {
    options.push({ value: current, label: projectLabel(linked, connections.length > 1) })
  }
  return (
    <div className="flex flex-wrap items-center gap-2">
      <span className="text-xs text-fg2">{t.project.label}</span>
      <Select<string>
        className="w-[240px]"
        aria-label={t.project.label}
        value={current}
        options={options}
        disabled={!canLink || link.isPending || projects.isLoading}
        onChange={(value) => link.mutate(value)}
      />
      {!canLink ? <span className="text-xs text-fg3">{t.project.noPermission}</span> : null}
      {projects.isError ? <span className="text-xs text-danger">{apiErrorMessage(projects.error, base.common.error)}</span> : null}
    </div>
  )
}

/** The app's revenue over the store performance tab's period and store. */
export function RevenueSection({ context, range, store }: { context: WorkspaceContext; range: DashboardRange; store: StoreKind | null }) {
  const t = useDashboardText()
  const metricsText = useStoreMetricsText()
  const { lang } = useI18n()
  const format = useFormat()
  const { app, organizationId } = context
  const filter = useMemo(() => ({ ...range, AppId: app.Id, Store: store }), [range, app.Id, store])
  const report = useRevenue(organizationId, filter)
  const data = report.data
  const currency = data?.Currency ?? 'USD'
  const points = (data?.Daily ?? []).map((day) => ({ date: day.Date, value: day.Proceeds }))
  const revenueCat = data?.RevenueCatByApp?.[String(app.Id)] ?? null

  return (
    <section className="mt-4 grid gap-4" aria-label={t.revenue.title}>
      <div className="flex flex-wrap items-baseline gap-2">
        <h2 className="h2 m-0">{t.revenue.title}</h2>
        <span className="text-xs text-fg3">{interpolate(t.revenue.subtitle, { currency })}</span>
      </div>
      {report.isLoading ? (
        <CardSkeleton count={1} />
      ) : report.isError || !data ? (
        <ScreenState error={report.error} onRetry={() => void report.refetch()} />
      ) : (
        <>
          {data.Daily.length === 0 && data.Proceeds === 0 ? (
            <Callout tone="info">
              {t.revenue.noSource}{' '}
              <Link className="lnk" to="/dashboard#revenue-sources">
                {t.revenue.openSources}
              </Link>
            </Callout>
          ) : (
            <>
              <div className="grid grid-cols-2 gap-3 lg:grid-cols-3">
                <section className="card" aria-label={t.revenue.proceeds}>
                  <div className="card-b grid gap-1">
                    <span className="text-xs text-fg2">{t.revenue.proceeds}</span>
                    <b className="text-2xl tabular-nums">{formatMoney(data.Proceeds, currency, lang)}</b>
                    <ChangeBadge change={data.ProceedsChange} />
                    <span className="text-xs text-fg3">{t.source.stores}</span>
                  </div>
                </section>
                <section className="card" aria-label={t.revenue.sales}>
                  <div className="card-b grid gap-1">
                    <span className="text-xs text-fg2">{t.revenue.sales}</span>
                    <b className="text-2xl tabular-nums">{formatMoney(data.Sales, currency, lang)}</b>
                    <span className="text-xs text-fg3">{t.source.stores}</span>
                  </div>
                </section>
                <section className="card" aria-label={t.revenue.units}>
                  <div className="card-b grid gap-1">
                    <span className="text-xs text-fg2">{t.revenue.units}</span>
                    <b className="text-2xl tabular-nums">{formatCount(data.Units, lang)}</b>
                    <span className="text-xs text-fg3">{t.source.stores}</span>
                  </div>
                </section>
              </div>
              {data.Estimated ? <p className="m-0 text-xs text-fg3">{t.notes.estimated}</p> : null}
              {data.Unconverted.length > 0 ? (
                <p className="m-0 text-xs text-warning">{interpolate(t.notes.unconverted, { currencies: data.Unconverted.join(', ') })}</p>
              ) : null}
              <section className="card" aria-label={t.revenue.chart}>
                <div className="card-b">
                  {points.some((point) => point.value !== 0) ? (
                    <MetricChart
                      points={points}
                      label={interpolate(t.revenue.chartLabel, { from: format.date(data.From), to: format.date(data.To) })}
                      formatValue={(value) => formatMoney(value, currency, lang)}
                      formatDate={(date: DateOnly) => format.date(date)}
                    />
                  ) : (
                    <p className="m-0 text-[13px] text-fg2">{t.chart.empty}</p>
                  )}
                </div>
              </section>
              <div className="grid gap-4 lg:grid-cols-2">
                <SliceTable
                  title={t.revenue.byCountry}
                  rows={data.ByCountry}
                  currency={currency}
                  name={(row) => countryName(row.Key, lang, metricsText)}
                />
                <SliceTable
                  title={t.revenue.byProductType}
                  rows={data.ByProductType}
                  currency={currency}
                  name={(row) => productTypeLabel(row.Key, t)}
                />
              </div>
            </>
          )}
          {data.Subscriptions ? <SubscriptionsCard figures={data.Subscriptions} currency={currency} heading="h3" /> : null}
          <section className="card" aria-label={t.revenueCat.title}>
            <div className="card-h flex flex-wrap items-center gap-2">
              <h3 className="h3">{t.revenueCat.title}</h3>
              <span className="text-xs text-fg3">{t.revenueCat.apart}</span>
            </div>
            <div className="card-b grid gap-3">
              {revenueCat ? <RevenueCatFigures figures={revenueCat} currency={currency} /> : null}
              <ProjectLink context={context} />
            </div>
          </section>
        </>
      )}
    </section>
  )
}
