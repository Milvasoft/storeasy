import { Link } from 'react-router-dom'
import { StoreTag, storeName } from '@/components/ui/Badge'
import { InfoTip } from '@/components/ui/InfoTip'
import { ScreenState } from '@/components/ui/ScreenState'
import { Stat, StatGrid } from '@/components/ui/Stats'
import { CardSkeleton } from '@/components/ui/primitives'
import type { StoreKind } from '@/lib/api/types'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { useDownloadTotals } from './api'
import { useStoreMetricsText } from './i18n'
import { formatMetric } from './labels'
import type { DownloadTotalDto } from './types'

// Downloads over all time, apart from the period picked on the page: every app ranked for the organization, and one app
// store by store.

function useStoreLabel() {
  const t = useStoreMetricsText()
  const { t: base } = useI18n()
  return (store: StoreKind | null) => (store == null ? t.allTime.ownStore : storeName(store, base.enums.store))
}

/** How far back the count goes; a count without the store's whole history says so. */
function Since({ total }: { total: DownloadTotalDto }) {
  const t = useStoreMetricsText()
  const format = useFormat()
  if (!total.Since) {
    return null
  }
  const date = format.date(total.Since)
  return (
    <span className="flex items-center gap-1.5 text-xs text-fg2">
      {total.Complete ? null : <InfoTip text={interpolate(t.allTime.partial, { date })} />}
      <span>{interpolate(t.allTime.since, { date })}</span>
    </span>
  )
}

function Heading() {
  const t = useStoreMetricsText()
  return (
    <div className="card-h flex flex-wrap items-center gap-2">
      <InfoTip text={t.allTime.info} />
      <h2 className="h3">{t.allTime.title}</h2>
      <span className="text-xs text-fg2">{t.allTime.period}</span>
    </div>
  )
}

function Figures({ total, stores }: { total: DownloadTotalDto; stores: (DownloadTotalDto & { Store: StoreKind | null })[] }) {
  const t = useStoreMetricsText()
  const { lang } = useI18n()
  const storeLabel = useStoreLabel()
  const value = (item: DownloadTotalDto) => (item.Downloads == null ? t.allTime.none : formatMetric('Downloads', item.Downloads, lang))
  return (
    <StatGrid className="grid-cols-2 sm:grid-cols-[repeat(auto-fit,minmax(170px,1fr))]">
      <Stat label={t.allTime.total} value={value(total)}>
        <Since total={total} />
      </Stat>
      {stores.map((item) => (
        <Stat key={item.Store ?? 'own'} label={storeLabel(item.Store)} value={value(item)}>
          <Since total={item} />
        </Stat>
      ))}
    </StatGrid>
  )
}

/** One app's downloads over all time. Shows nothing for an app without a store that reports downloads. */
export function AppDownloadTotals({ organizationId, appId }: { organizationId: number; appId: number }) {
  const t = useStoreMetricsText()
  const totals = useDownloadTotals(organizationId, appId)
  if (totals.isLoading) {
    return <CardSkeleton count={1} />
  }
  if (totals.isError || !totals.data) {
    return <ScreenState error={totals.error} onRetry={() => void totals.refetch()} />
  }
  return totals.data.Stores.length === 0 ? null : (
    <section className="card" aria-label={t.allTime.title}>
      <Heading />
      <div className="card-b">
        <Figures total={totals.data} stores={totals.data.Stores} />
      </div>
    </section>
  )
}

/** The organization's downloads over all time, then every app, most downloads first. */
export function OrgDownloadTotals({ organizationId }: { organizationId: number }) {
  const t = useStoreMetricsText()
  const { lang } = useI18n()
  const storeLabel = useStoreLabel()
  const totals = useDownloadTotals(organizationId, null)
  if (totals.isLoading) {
    return <CardSkeleton count={1} />
  }
  if (totals.isError || !totals.data) {
    return <ScreenState error={totals.error} onRetry={() => void totals.refetch()} />
  }
  const { Apps: apps, Stores: stores } = totals.data
  return (
    <section className="card" aria-label={t.allTime.title}>
      <Heading />
      {apps.length === 0 ? (
        <p className="card-b m-0 text-[13px] text-fg2">{t.allTime.empty}</p>
      ) : (
        <>
          <div className="card-b">
            <Figures total={totals.data} stores={stores} />
          </div>
          <div className="tbl-w">
            <table className="tbl">
              <thead>
                <tr>
                  <th scope="col">{t.summary.app}</th>
                  <th scope="col" className="text-right">
                    {t.allTime.total}
                  </th>
                  {stores.map((store) => (
                    <th key={store.Store ?? 'own'} scope="col" className="text-right">
                      {store.Store == null ? (
                        storeLabel(null)
                      ) : (
                        <span className="inline-flex">
                          <StoreTag store={store.Store} small />
                        </span>
                      )}
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody>
                {apps.map((app) => (
                  <tr key={app.AppId}>
                    <th scope="row" className="font-normal">
                      <Link className="lnk" to={`/apps/${app.AppId}/store-performance`}>
                        {app.AppName}
                      </Link>
                    </th>
                    <td className="whitespace-nowrap text-right font-semibold tabular-nums">
                      {formatMetric('Downloads', app.Downloads, lang)}
                    </td>
                    {stores.map((store) => (
                      <td key={store.Store ?? 'own'} className="whitespace-nowrap text-right tabular-nums">
                        {formatMetric('Downloads', app.Stores.find((item) => item.Store === store.Store)?.Downloads, lang)}
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </section>
  )
}
