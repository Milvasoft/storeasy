import type { ReactNode } from 'react'
import { ExternalLink } from 'lucide-react'
import { Callout } from '@/components/ui/Feedback'
import { InfoTip } from '@/components/ui/InfoTip'
import { Modal } from '@/components/ui/Modal'
import { ScreenState } from '@/components/ui/ScreenState'
import { CardSkeleton } from '@/components/ui/primitives'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { formatCount, formatShare } from '@/features/dashboard/labels'
import { useMarketingProject } from './api'
import { useMarketingText } from './i18n'
import { formatDecimal, formatDuration, siteHost } from './labels'
import { MarketingBoard } from './MarketingBoard'
import type { MarketingFiguresDto, MarketingRange, MarketingSiteDetailDto, ProjectKey, SiteHighlight } from './types'

// One project's figures in a drawer: its days, and each site's visits, visit sources and Google searches.

function Fact({ label, info, value }: { label: string; info?: string; value: ReactNode }) {
  return (
    <div className="grid content-start gap-0.5 rounded-sm bg-bg2/70 px-3 py-2.5">
      <dt className="flex items-center gap-1.5 text-xs text-fg2">
        {info ? <InfoTip text={info} /> : null}
        {label}
      </dt>
      <dd className="m-0 text-[15px] font-semibold tabular-nums">{value}</dd>
    </div>
  )
}

function SearchFacts({ figures }: { figures: MarketingFiguresDto }) {
  const t = useMarketingText()
  const { lang } = useI18n()
  return (
    <dl className="m-0 grid grid-cols-2 gap-1.5 sm:grid-cols-3" aria-label={t.detail.figures}>
      <Fact label={t.impressions} value={formatCount(figures.SearchImpressions.Value, lang)} />
      <Fact label={t.position} info={t.positionInfo} value={formatDecimal(figures.SearchPosition.Value, lang)} />
      <Fact label={t.storePageViews} value={formatCount(figures.StorePageViews.Value, lang)} />
    </dl>
  )
}

function HighlightTable({ title, rows, search, empty }: { title: string; rows: SiteHighlight[]; search?: boolean; empty: string }) {
  const t = useMarketingText()
  const { lang } = useI18n()
  return (
    <div className="grid content-start gap-1.5">
      {rows.length === 0 ? (
        <>
          <h4 className="m-0 text-[13px] font-semibold">{title}</h4>
          <p className="m-0 text-xs text-fg3">{empty}</p>
        </>
      ) : (
        <div className="tbl-w relative !overflow-x-auto">
          <table className="tbl" aria-label={title}>
            <thead>
              <tr>
                <th scope="col">{title}</th>
                <th scope="col" className="text-right">
                  {search ? t.detail.clicks : t.detail.visits}
                </th>
                {search ? (
                  <>
                    <th scope="col" className="text-right">
                      {t.detail.impressions}
                    </th>
                    <th scope="col" className="text-right">
                      {t.detail.position}
                    </th>
                  </>
                ) : null}
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={row.Name ?? ''}>
                  <th scope="row" className="min-w-[140px] !whitespace-normal font-normal">
                    {row.Name ? siteHost(row.Name) : t.detail.direct}
                  </th>
                  <td className="whitespace-nowrap text-right tabular-nums">{formatCount(row.Count, lang)}</td>
                  {search ? (
                    <>
                      <td className="whitespace-nowrap text-right tabular-nums">{formatCount(row.Impressions, lang)}</td>
                      <td className="whitespace-nowrap text-right tabular-nums">{formatDecimal(row.Position, lang)}</td>
                    </>
                  ) : null}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}

function SiteDetail({ detail }: { detail: MarketingSiteDetailDto }) {
  const t = useMarketingText()
  const { lang } = useI18n()
  const format = useFormat()
  const { Site: site, Engagement: engagement, Highlights: highlights } = detail
  return (
    <article className="grid gap-3" aria-label={site.Name}>
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <h3 className="h3 m-0">{site.Name}</h3>
        {site.Url ? (
          <a className="lnk text-xs" href={site.Url} target="_blank" rel="noreferrer">
            {siteHost(site.Url)}
          </a>
        ) : null}
        {site.DashboardUrl ? (
          <a
            className="lnk ml-auto inline-flex items-center gap-1 text-xs"
            href={site.DashboardUrl}
            target="_blank"
            rel="noreferrer"
            aria-label={interpolate(t.detail.openPanelLabel, { name: site.Name })}
          >
            {t.detail.openPanel}
            <ExternalLink className="h-3.5 w-3.5" aria-hidden />
          </a>
        ) : null}
      </div>
      {site.SyncError ? (
        <Callout tone="warning">
          {t.sources.readFailed}
          <span className="mono mt-1 block text-xs text-fg3">{site.SyncError}</span>
        </Callout>
      ) : null}
      {engagement ? (
        <dl className="m-0 grid grid-cols-2 gap-1.5 sm:grid-cols-4">
          <Fact label={t.metric.Visits} value={formatCount(detail.Figures.Visits.Value, lang)} />
          <Fact label={t.detail.pagesPerVisit} value={formatDecimal(engagement.PagesPerVisit, lang)} />
          <Fact label={t.detail.bounceRate} info={t.detail.bounceRateInfo} value={formatShare(engagement.BounceRate, lang)} />
          <Fact label={t.detail.visitLength} value={formatDuration(engagement.VisitSeconds)} />
        </dl>
      ) : (
        <p className="m-0 text-xs text-fg3">{t.detail.noVisits}</p>
      )}
      {highlights ? (
        <>
          <p className="m-0 text-xs text-fg3">
            {interpolate(t.detail.listsPeriod, { from: format.date(highlights.From), to: format.date(highlights.To) })}
          </p>
          <HighlightTable title={t.detail.referrers} rows={highlights.Referrers} empty={t.detail.noReferrers} />
          {site.SearchLatestDate ? (
            <>
              <HighlightTable title={t.detail.queries} rows={highlights.Queries} search empty={t.detail.noQueries} />
              <HighlightTable title={t.detail.pages} rows={highlights.Pages} search empty={t.detail.noQueries} />
            </>
          ) : (
            <p className="m-0 text-xs text-fg3">{t.detail.searchMissing}</p>
          )}
        </>
      ) : (
        <p className="m-0 text-xs text-fg3">{t.detail.listsMissing}</p>
      )}
    </article>
  )
}

export function ProjectDetail({
  organizationId,
  project,
  name,
  range,
  onClose,
}: {
  organizationId: number
  project: ProjectKey
  // Shown until the detail itself arrives.
  name?: string
  range: MarketingRange
  onClose: () => void
}) {
  const t = useMarketingText()
  const format = useFormat()
  const detail = useMarketingProject(organizationId, project, range)
  const data = detail.data
  return (
    <Modal
      open
      variant="drawer"
      onClose={onClose}
      title={data?.Project.Name ?? name ?? t.projects.project}
      description={data ? `${format.date(data.From)} - ${format.date(data.To)}` : undefined}
      panelClassName="sm:!w-[720px] sm:max-w-[calc(100vw-48px)]"
    >
      {detail.isLoading ? (
        <CardSkeleton />
      ) : detail.isError || !data ? (
        <ScreenState error={detail.error} onRetry={() => void detail.refetch()} />
      ) : (
        <div className="grid gap-5">
          <div className="grid gap-1.5">
            <MarketingBoard
              compact
              figures={data.Project.Figures}
              daily={data.Daily}
              currency={data.Currency}
              from={data.From}
              to={data.To}
            />
            <SearchFacts figures={data.Project.Figures} />
          </div>
          {data.Sites.length === 0 ? (
            <p className="m-0 text-[13px] text-fg2">{t.detail.noSites}</p>
          ) : (
            data.Sites.map((site) => <SiteDetail key={site.Site.Id} detail={site} />)
          )}
        </div>
      )}
    </Modal>
  )
}
