import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Badge } from '@/components/ui/Badge'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { Callout } from '@/components/ui/Feedback'
import { ScreenState } from '@/components/ui/ScreenState'
import { Button, CardSkeleton } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { ConnectionStatus } from '@/lib/api/types'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { connectionStatusLabel } from '@/lib/jobs/labels'
import { showToast } from '@/lib/toast/toast'
import { marketingApi, marketingKeys, useMarketingSources } from './api'
import { useMarketingText } from './i18n'
import { siteHost } from './labels'
import type { MarketingSiteDto, OpenPanelConnectionDto } from './types'

function ConnectionRow({
  connection,
  organizationId,
  canManage,
  onChange,
}: {
  connection: OpenPanelConnectionDto | null
  organizationId: number
  canManage: boolean
  onChange: () => void
}) {
  const t = useMarketingText()
  const { t: base } = useI18n()
  const format = useFormat()
  const confirm = useConfirm()
  const queryClient = useQueryClient()
  const remove = useMutation({
    mutationFn: () => marketingApi.removeConnection(organizationId),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(t.sources.removed, 'success')
      void queryClient.invalidateQueries({ queryKey: marketingKeys.all })
    },
    onError: (failure) => showToast(apiErrorMessage(failure, base.common.error), 'error'),
  })

  const askRemove = async () => {
    const ok = await confirm({
      title: t.sources.removeTitle,
      message: t.sources.removeBody,
      confirmLabel: t.sources.remove,
      danger: true,
    })
    if (ok) {
      remove.mutate()
    }
  }

  if (!connection) {
    return (
      <div className="flex flex-wrap items-center gap-2">
        <h3 className="m-0 text-[13px] font-medium">{t.sources.openPanel}</h3>
        <Badge small>{t.sources.notConnected}</Badge>
        {canManage ? (
          <Button size="sm" className="ml-auto" onClick={onChange}>
            {t.connect.action}
          </Button>
        ) : null}
      </div>
    )
  }

  return (
    <div className="grid gap-2">
      <div className="flex flex-wrap items-center gap-2">
        <h3 className="m-0 text-[13px] font-medium">{t.sources.openPanel}</h3>
        <Badge small tone={connection.Status === ConnectionStatus.Verified ? 'success' : 'warning'}>
          {connectionStatusLabel(connection.Status, base)}
        </Badge>
        {connection.LastVerifiedDate ? (
          <span className="text-xs text-fg3">
            {interpolate(t.sources.verified, { time: format.relative(connection.LastVerifiedDate) })}
          </span>
        ) : null}
        {canManage ? (
          <span className="ml-auto flex gap-1">
            <Button size="sm" variant="ghost" aria-label={t.sources.changeLabel} data-tour="marketing-connection-change" onClick={onChange}>
              {t.sources.change}
            </Button>
            <Button
              size="sm"
              variant="ghost"
              aria-label={t.sources.removeLabel}
              loading={remove.isPending}
              data-tour="marketing-connection-remove"
              onClick={() => void askRemove()}
            >
              {t.sources.remove}
            </Button>
          </span>
        ) : null}
      </div>
      <span className="mono break-all text-xs text-fg2">
        {connection.BaseUrl} · {interpolate(t.sources.client, { id: connection.ClientId })}
      </span>
      {connection.FollowProjects ? <span className="text-xs text-fg3">{t.sources.follows}</span> : null}
      {connection.LastVerifyError ? (
        <Callout tone="warning">
          {t.sources.failing}
          <span className="mono mt-1 block text-xs text-fg3">{connection.LastVerifyError}</span>
        </Callout>
      ) : null}
    </div>
  )
}

function SiteRow({
  site,
  organizationId,
  canEdit,
  canChange,
  appName,
  onEdit,
}: {
  site: MarketingSiteDto
  organizationId: number
  canEdit: boolean
  canChange: boolean
  appName: (appId: number) => string
  onEdit: () => void
}) {
  const t = useMarketingText()
  const { t: base } = useI18n()
  const format = useFormat()
  const confirm = useConfirm()
  const queryClient = useQueryClient()
  const source = site.ProjectName ?? site.ProjectId
  const remove = useMutation({
    mutationFn: () => marketingApi.removeSite(organizationId, site.Id),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(t.sources.siteRemoved, 'success')
      void queryClient.invalidateQueries({ queryKey: marketingKeys.all })
      void queryClient.invalidateQueries({ queryKey: marketingKeys.projects(organizationId) })
    },
    onError: (failure) => showToast(apiErrorMessage(failure, base.common.error), 'error'),
  })

  const askRemove = async () => {
    const ok = await confirm({
      title: t.sources.removeSiteTitle,
      message: interpolate(t.sources.removeSiteBody, { name: site.Name }),
      confirmLabel: t.sources.removeSite,
      danger: true,
    })
    if (ok) {
      remove.mutate()
    }
  }

  return (
    <li className="grid gap-2 rounded-sm bg-bg2/70 px-3 py-2.5" aria-label={site.Name}>
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <span className="grid min-w-0 flex-1 basis-[200px] gap-0.5">
          <span className="text-[13px] font-medium">{site.Name}</span>
          <span className="text-xs text-fg2">
            {[site.AppId != null ? appName(site.AppId) : '', site.Url ? siteHost(site.Url) : '', source !== site.Name ? source : '']
              .filter(Boolean)
              .join(' · ')}
          </span>
        </span>
        <span className="grid gap-0.5 text-xs text-fg3 sm:justify-items-end">
          <span>{site.SyncedDate ? interpolate(t.sources.lastRead, { time: format.relative(site.SyncedDate) }) : t.sources.neverRead}</span>
          {site.SyncedDate ? (
            <span>
              {site.SearchLatestDate
                ? interpolate(t.sources.searchUntil, { date: format.date(site.SearchLatestDate) })
                : t.sources.searchNone}
            </span>
          ) : null}
        </span>
        {canEdit ? (
          <span className="flex gap-1 max-sm:-ml-2.5 max-sm:w-full">
            {canChange ? (
              <Button size="sm" variant="ghost" aria-label={interpolate(t.sources.editSiteLabel, { name: site.Name })} onClick={onEdit}>
                {t.sources.editSite}
              </Button>
            ) : null}
            <Button
              size="sm"
              variant="ghost"
              aria-label={interpolate(t.sources.removeSiteLabel, { name: site.Name })}
              loading={remove.isPending}
              onClick={() => void askRemove()}
            >
              {t.sources.removeSite}
            </Button>
          </span>
        ) : null}
      </div>
      {site.SyncError ? (
        <Callout tone="warning">
          {t.sources.readFailed}
          <span className="mono mt-1 block text-xs text-fg3">{site.SyncError}</span>
        </Callout>
      ) : null}
    </li>
  )
}

/** Where the visits and searches come from: the OpenPanel connection and the sites read through it. */
export function MarketingSources({
  organizationId,
  canManage,
  canEdit,
  appName,
  onConnect,
  onEditSite,
}: {
  organizationId: number
  canManage: boolean
  canEdit: boolean
  appName: (appId: number) => string
  onConnect: (connection: OpenPanelConnectionDto | null) => void
  onEditSite: (site: MarketingSiteDto) => void
}) {
  const t = useMarketingText()
  const sources = useMarketingSources(organizationId)
  return (
    <section id="marketing-sources" className="card" aria-label={t.sources.title}>
      <div className="card-h">
        <h2 className="h3">{t.sources.title}</h2>
      </div>
      <div className="card-b grid gap-4">
        {sources.isLoading ? (
          <CardSkeleton count={1} />
        ) : sources.isError || !sources.data ? (
          <ScreenState error={sources.error} onRetry={() => void sources.refetch()} />
        ) : (
          <>
            <ConnectionRow
              connection={sources.data.Connection}
              organizationId={organizationId}
              canManage={canManage}
              onChange={() => onConnect(sources.data.Connection)}
            />
            <div className="grid gap-2">
              <h3 className="m-0 text-[13px] font-medium">{t.sources.sites}</h3>
              {sources.data.Sites.length === 0 ? (
                <p className="m-0 text-xs text-fg3">{t.sources.noSites}</p>
              ) : (
                <ul className="m-0 grid list-none gap-1.5 p-0" aria-label={t.sources.sites}>
                  {sources.data.Sites.map((site) => (
                    <SiteRow
                      key={site.Id}
                      site={site}
                      organizationId={organizationId}
                      canEdit={canEdit}
                      canChange={sources.data.Connection != null}
                      appName={appName}
                      onEdit={() => onEditSite(site)}
                    />
                  ))}
                </ul>
              )}
            </div>
          </>
        )}
      </div>
    </section>
  )
}
