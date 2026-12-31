import { useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Megaphone, Plus, RefreshCw } from 'lucide-react'
import { Callout } from '@/components/ui/Feedback'
import { InfoTip } from '@/components/ui/InfoTip'
import { ScreenState } from '@/components/ui/ScreenState'
import { Button, CardSkeleton, EmptyState, PageHeader } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { OrgPermission } from '@/lib/api/types'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { useCurrentOrganization, useOrganization } from '@/lib/org/OrganizationContext'
import { showToast } from '@/lib/toast/toast'
import { useLiveRefresh } from '@/features/notifications/live'
import { RangePicker, toRange, type RangeChoice } from '@/features/store-metrics/RangeControls'
import { marketingApi, marketingKeys, useMarketingOverview } from './api'
import { useMarketingText } from './i18n'
import { keyOf, metricsOfAll, parseProjectParam, projectParam } from './labels'
import { MarketingBoard } from './MarketingBoard'
import { ConnectionForm, SiteForm } from './MarketingForms'
import { MarketingSources } from './MarketingSources'
import { ProjectDetail } from './ProjectDetail'
import { ProjectForm } from './ProjectForm'
import { ProjectsTable } from './ProjectsTable'
import {
  MarketingPartKind,
  type MarketingPart,
  type MarketingProjectDto,
  type MarketingSiteDto,
  type OpenPanelConnectionDto,
  type ProjectKey,
} from './types'

// The marketing screen: how every project is found, be it a website, an app or a package. Site visits and Google searches
// come from the organization's OpenPanel, downloads and revenue from the stores and the registries. Everything is read from
// storeasy's own daily rows; opening the screen asks nobody.

const LIVE_TYPES = ['job.succeeded', 'job.failed'] as const

type OpenForm =
  | { kind: 'connection'; connection: OpenPanelConnectionDto | null }
  | { kind: 'site'; site?: MarketingSiteDto; appId?: number }
  | { kind: 'project'; project?: { id: number; name: string }; start?: { name: string; part: MarketingPart } }

const PART_KINDS: Record<Exclude<ProjectKey['Kind'], 'project'>, MarketingPartKind> = {
  app: MarketingPartKind.App,
  site: MarketingPartKind.Site,
  group: MarketingPartKind.PackageGroup,
  package: MarketingPartKind.Package,
}

/** The form that changes a project put together, or starts one with the app, site or package of a row. */
function combineForm(row: MarketingProjectDto): OpenForm {
  const { Kind: kind, Id: id } = keyOf(row)
  return kind === 'project'
    ? { kind: 'project', project: { id, name: row.Name } }
    : { kind: 'project', start: { name: row.Name, part: { Kind: PART_KINDS[kind], Id: id } } }
}

export function MarketingPage() {
  const t = useMarketingText()
  const { t: base } = useI18n()
  const format = useFormat()
  const organization = useCurrentOrganization()
  const { can } = useOrganization()
  const queryClient = useQueryClient()
  const [params, setParams] = useSearchParams()
  const [range, setRange] = useState<RangeChoice>({ days: 30 })
  const [form, setForm] = useState<OpenForm | null>(null)
  const overview = useMarketingOverview(organization.Id, toRange(range))
  useLiveRefresh(LIVE_TYPES, marketingKeys.all)
  const editor = can(OrgPermission.EditContent)
  const manager = can(OrgPermission.ManageConnections)
  const sync = useMutation({
    mutationFn: () => marketingApi.sync(organization.Id),
    meta: { silentError: true },
    onSuccess: () => showToast(t.fetchStarted, 'success'),
    onError: (failure) => showToast(apiErrorMessage(failure, base.common.error), 'error'),
    onSettled: () => void queryClient.invalidateQueries({ queryKey: marketingKeys.all }),
  })
  const data = overview.data
  const apps = useMemo(
    () => (data?.Projects ?? []).flatMap((project) => project.Apps.map((app) => ({ id: app.Id, name: app.Name }))),
    [data?.Projects],
  )
  const appName = (appId: number) => apps.find((app) => app.id === appId)?.name ?? t.sources.hiddenApp
  const hasSites = (data?.Projects ?? []).some((project) => project.Sites.length > 0)
  const canAddSite = editor && data?.HasConnection === true
  const project = parseProjectParam(params.get('project'))
  const closeDetail = () => setParams({}, { replace: true })

  return (
    <>
      <PageHeader
        title={t.title}
        subtitle={t.subtitle}
        actions={
          data?.HasConnection ? (
            <>
              <Button
                loading={sync.isPending}
                disabled={!editor}
                title={!editor ? t.fetchNoPermission : undefined}
                data-tour="marketing-fetch"
                onClick={() => sync.mutate()}
              >
                <RefreshCw aria-hidden />
                {sync.isPending ? t.fetching : t.fetchNow}
              </Button>
              {editor ? (
                <Button variant="primary" data-tour="marketing-add-site" onClick={() => setForm({ kind: 'site' })}>
                  <Plus aria-hidden />
                  {t.addSite}
                </Button>
              ) : null}
            </>
          ) : null
        }
      />
      <div className="mb-3 flex flex-wrap items-center gap-2">
        <RangePicker value={range} onChange={setRange} />
      </div>

      {overview.isLoading ? (
        <CardSkeleton />
      ) : overview.isError || !data ? (
        <ScreenState error={overview.error} onRetry={() => void overview.refetch()} />
      ) : (
        <div className="grid gap-4">
          <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-fg3">
            <span>
              {interpolate(t.showing, {
                from: format.date(data.From),
                to: format.date(data.To),
                previousFrom: format.date(data.PreviousFrom),
                previousTo: format.date(data.PreviousTo),
              })}
            </span>
            {data.SearchThrough ? (
              <span className="inline-flex items-center gap-1.5">
                <InfoTip text={t.searchThroughInfo} />
                {interpolate(t.searchThrough, { date: format.date(data.SearchThrough) })}
              </span>
            ) : null}
          </div>
          {!data.HasConnection ? (
            <Callout tone="info" title={t.connect.title}>
              {t.connect.body}
              {manager ? (
                <Button
                  variant="primary"
                  className="mt-3 flex"
                  data-tour="marketing-connect"
                  onClick={() => setForm({ kind: 'connection', connection: null })}
                >
                  {t.connect.action}
                </Button>
              ) : (
                <span className="mt-2 block text-xs text-fg3">{t.connect.noPermission}</span>
              )}
            </Callout>
          ) : !hasSites ? (
            <Callout tone="info">{t.connect.noSites}</Callout>
          ) : null}
          <MarketingBoard
            metrics={metricsOfAll(data.Projects)}
            figures={data.Totals}
            daily={data.Daily}
            currency={data.Currency}
            from={data.From}
            to={data.To}
          />
          {data.Projects.length === 0 ? (
            <EmptyState icon={<Megaphone aria-hidden />} title={t.projects.title} description={t.projects.empty} />
          ) : (
            <ProjectsTable
              projects={data.Projects}
              metrics={metricsOfAll(data.Projects)}
              currency={data.Currency}
              onAddSite={canAddSite ? (appId) => setForm({ kind: 'site', appId }) : undefined}
              onCombine={editor && data.Projects.length > 1 ? () => setForm({ kind: 'project' }) : undefined}
            />
          )}
        </div>
      )}

      <div className="mt-4">
        <MarketingSources
          organizationId={organization.Id}
          canManage={manager}
          canEdit={editor}
          appName={appName}
          onConnect={(connection) => setForm({ kind: 'connection', connection })}
          onEditSite={(site) => setForm({ kind: 'site', site })}
        />
      </div>

      {project ? (
        <ProjectDetail
          organizationId={organization.Id}
          project={project}
          name={data?.Projects.find((item) => projectParam(keyOf(item)) === projectParam(project))?.Name}
          range={toRange(range)}
          onCombine={
            editor
              ? (row) => {
                  closeDetail()
                  setForm(combineForm(row))
                }
              : undefined
          }
          onClose={closeDetail}
        />
      ) : null}
      {form?.kind === 'connection' ? (
        <ConnectionForm organizationId={organization.Id} connection={form.connection} onClose={() => setForm(null)} />
      ) : null}
      {form?.kind === 'project' ? (
        <ProjectForm organizationId={organization.Id} project={form.project} start={form.start} onClose={() => setForm(null)} />
      ) : null}
      {form?.kind === 'site' ? (
        <SiteForm organizationId={organization.Id} site={form.site} appId={form.appId} apps={apps} onClose={() => setForm(null)} />
      ) : null}
    </>
  )
}
