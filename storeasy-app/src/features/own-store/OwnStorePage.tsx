import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { ExternalLink, Package, Plus, QrCode as QrIcon, Settings, Smartphone } from 'lucide-react'
import { Badge } from '@/components/ui/Badge'
import { Callout } from '@/components/ui/Feedback'
import { ScreenState } from '@/components/ui/ScreenState'
import { Button, CardSkeleton, EmptyState, PageHeader } from '@/components/ui/primitives'
import { OrgPermission } from '@/lib/api/types'
import { useFormat } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { useCurrentOrganization, useOrganization } from '@/lib/org/OrganizationContext'
import { ARTIFACT_PROGRESS_EVENT, useIntakeApps } from '@/features/intake/IntakeShell'
import { useLiveRefresh } from '@/features/notifications/live'
import { CopyButton } from '@/features/tokens/ShownOnce'
import { ownStoreKeys, useOwnStore } from './api'
import { AppDetail } from './AppDetail'
import { useOwnStoreText } from './i18n'
import { shortUrl, versionText, visibilityText, visibilityTone } from './labels'
import { QrDialog } from './QrCode'
import { AppForm, StoreForm } from './StoreForms'
import { StoreAppIcon } from './StoreAppIcon'
import type { StorefrontAppDto, StorefrontDto } from './types'

// "My store": the organization's own Android store. The apps on its page, what is offered now, and what waits to be
// published; one app opens in a drawer (?app=<id>).

const LIVE_TYPES = [ARTIFACT_PROGRESS_EVENT] as const

function Welcome({ canCreate, manager, onCreate }: { canCreate: boolean; manager: boolean; onCreate: () => void }) {
  const t = useOwnStoreText()
  return (
    <section className="grid gap-8 rounded-lg bg-surface p-6 sm:p-10">
      <div className="grid max-w-[62ch] gap-4">
        <h2 className="h2 text-balance !text-[26px]">{t.create.title}</h2>
        <p className="m-0 text-[15px] text-fg2">{t.create.body}</p>
        {canCreate && manager ? (
          <span>
            <Button variant="primary" size="lg" data-tour="own-store-create" onClick={onCreate}>
              {t.create.action}
            </Button>
          </span>
        ) : (
          <Callout tone="info">{canCreate ? t.create.noPermission : t.create.notAllowed}</Callout>
        )}
      </div>
      <dl className="m-0 grid gap-x-8 gap-y-5 md:grid-cols-3">
        {t.create.points.map((point) => (
          <div key={point.title} className="grid content-start gap-1">
            <dt className="text-[14px] font-semibold">{point.title}</dt>
            <dd className="m-0 text-[13.5px] text-fg2">{point.body}</dd>
          </div>
        ))}
      </dl>
      <p className="m-0 flex items-center gap-2 text-[13px] text-fg3">
        <Smartphone className="h-4 w-4 flex-none" aria-hidden />
        {t.create.android}
      </p>
    </section>
  )
}

function StoreBar({ store, apps, onQr }: { store: StorefrontDto; apps: StorefrontAppDto[]; onQr: () => void }) {
  const t = useOwnStoreText()
  const format = useFormat()
  const figures = [
    { label: t.store.appCount, value: apps.filter((app) => app.Current).length },
    { label: t.store.downloads30, value: apps.reduce((sum, app) => sum + app.RecentDownloads, 0) },
    { label: t.store.downloadsAll, value: apps.reduce((sum, app) => sum + app.Downloads, 0) },
  ]
  return (
    <section className="flex flex-wrap items-center gap-x-10 gap-y-5 rounded-lg bg-surface p-5" aria-label={store.Title}>
      <div className="grid min-w-0 flex-1 basis-[320px] gap-2.5">
        <div className="flex flex-wrap items-center gap-2">
          <h2 className="h3">{store.Title}</h2>
          <Badge small dot tone={store.IsOpen ? 'success' : 'warning'}>
            {store.IsOpen ? t.store.open : t.store.closed}
          </Badge>
        </div>
        <span className="mono break-all text-[13px] text-fg2">{shortUrl(store.Url)}</span>
        <span className="flex flex-wrap gap-1.5">
          <CopyButton value={store.Url} label={t.store.copyAddress} />
          <Button size="sm" aria-label={t.store.qrLabel} data-tour="own-store-qr" onClick={onQr}>
            <QrIcon aria-hidden />
            {t.store.qr}
          </Button>
          <a className="btn sm" href={store.Url} target="_blank" rel="noopener noreferrer" data-tour="own-store-visit">
            <ExternalLink aria-hidden />
            {t.store.visit}
          </a>
        </span>
      </div>
      <dl className="m-0 flex flex-wrap gap-x-9 gap-y-3">
        {figures.map((figure) => (
          <div key={figure.label} className="grid gap-0.5">
            <dt className="text-xs text-fg2">{figure.label}</dt>
            <dd className="m-0 font-display text-[24px] font-bold leading-tight tabular-nums">{format.number(figure.value)}</dd>
          </div>
        ))}
      </dl>
    </section>
  )
}

function AppCard({ app }: { app: StorefrontAppDto }) {
  const t = useOwnStoreText()
  const format = useFormat()
  return (
    <li className="relative grid content-start gap-4 rounded-lg bg-surface p-5 transition-colors duration-1 focus-within:bg-bg2 hover:bg-bg2">
      <div className="flex items-start gap-3.5">
        <StoreAppIcon name={app.Name} slug={app.Slug} url={app.IconUrl} className="l" />
        <div className="grid min-w-0 flex-1 gap-1">
          <h3 className="m-0 truncate text-[15.5px] font-semibold">
            <Link
              className="text-fg no-underline after:absolute after:inset-0 after:rounded-lg after:content-['']"
              to={`?app=${app.Id}`}
              aria-label={interpolate(t.app.openLabel, { name: app.Name })}
            >
              {app.Name}
            </Link>
          </h3>
          {app.Summary ? <p className="m-0 line-clamp-2 text-[13px] text-fg2">{app.Summary}</p> : null}
          <span>
            <Badge small tone={visibilityTone(app.Visibility)}>
              {visibilityText(app.Visibility, t).label}
            </Badge>
          </span>
        </div>
      </div>
      {app.Current ? (
        <p className="m-0 text-[13px] text-fg2">
          <b className="font-semibold text-fg">{versionText(app.Current)}</b> ·{' '}
          {interpolate(t.app.published, { time: format.date(app.Current.PublishedDate) })} ·{' '}
          {interpolate(t.app.downloads, { count: format.number(app.Downloads) })}
        </p>
      ) : !app.Waiting ? (
        <p className="m-0 text-[13px] text-fg3">{t.app.noRelease}</p>
      ) : null}
      {app.Waiting ? (
        <p className="m-0 flex items-center gap-2 text-[13px] font-medium text-accent-text">
          <Package className="h-4 w-4 flex-none" aria-hidden />
          {interpolate(t.app.waiting, { version: versionText(app.Waiting) })}
        </p>
      ) : null}
    </li>
  )
}

type OpenForm = { kind: 'store' } | { kind: 'app'; app?: StorefrontAppDto } | { kind: 'qr' }

export function OwnStorePage() {
  const t = useOwnStoreText()
  const organization = useCurrentOrganization()
  const { can } = useOrganization()
  const [params, setParams] = useSearchParams()
  const [form, setForm] = useState<OpenForm | null>(null)
  const overview = useOwnStore(organization.Id)
  const intakeApps = useIntakeApps()
  useLiveRefresh(LIVE_TYPES, ownStoreKeys.all)
  const rights = {
    edit: can(OrgPermission.EditContent),
    upload: can(OrgPermission.ReleaseTest),
    publish: can(OrgPermission.ReleaseProduction),
  }
  const manager = can(OrgPermission.ManageOrganization)
  const data = overview.data
  const store = data?.Store ?? null
  const apps = data?.Apps ?? []
  const openId = Number(params.get('app')) || null
  const open = (app: StorefrontAppDto | null) => setParams(app ? { app: String(app.Id) } : {}, { replace: true })
  const choices = (intakeApps.data ?? [])
    .filter((item) => !apps.some((app) => app.AppId === item.Id))
    .map((item) => ({ id: item.Id, name: item.Name ?? '' }))

  return (
    <>
      <PageHeader
        title={t.title}
        subtitle={t.subtitle}
        actions={
          store ? (
            <>
              {manager ? (
                <Button data-tour="own-store-settings" onClick={() => setForm({ kind: 'store' })}>
                  <Settings aria-hidden />
                  {t.store.settings}
                </Button>
              ) : null}
              {rights.edit ? (
                <Button variant="primary" data-tour="own-store-add-app" onClick={() => setForm({ kind: 'app' })}>
                  <Plus aria-hidden />
                  {t.store.addApp}
                </Button>
              ) : null}
            </>
          ) : null
        }
      />
      {overview.isLoading ? (
        <CardSkeleton />
      ) : overview.isError || !data ? (
        <ScreenState error={overview.error} onRetry={() => void overview.refetch()} />
      ) : !store ? (
        <Welcome canCreate={data.CanCreate} manager={manager} onCreate={() => setForm({ kind: 'store' })} />
      ) : (
        <div className="grid grid-cols-1 gap-4">
          <StoreBar store={store} apps={apps} onQr={() => setForm({ kind: 'qr' })} />
          {apps.length === 0 ? (
            <EmptyState
              icon={<Package aria-hidden />}
              title={t.store.empty}
              description={t.store.emptyBody}
              action={rights.edit ? <Button onClick={() => setForm({ kind: 'app' })}>{t.store.addApp}</Button> : undefined}
            />
          ) : (
            <ul className="m-0 grid list-none gap-4 p-0 md:grid-cols-2 2xl:grid-cols-3">
              {apps.map((app) => (
                <AppCard key={app.Id} app={app} />
              ))}
            </ul>
          )}
        </div>
      )}

      {store && openId && form?.kind !== 'app' ? (
        <AppDetail
          key={openId}
          organizationId={organization.Id}
          storefrontAppId={openId}
          name={apps.find((app) => app.Id === openId)?.Name}
          rights={rights}
          onEdit={(app) => setForm({ kind: 'app', app })}
          onClose={() => open(null)}
        />
      ) : null}
      {form?.kind === 'store' && data ? (
        <StoreForm
          organizationId={organization.Id}
          organizationName={organization.Name ?? ''}
          store={store}
          suggestedSlug={data.SuggestedSlug}
          onClose={() => setForm(null)}
        />
      ) : null}
      {form?.kind === 'app' ? (
        <AppForm
          organizationId={organization.Id}
          app={form.app}
          choices={choices}
          onSaved={(app) => {
            setForm(null)
            open(app)
          }}
          onClose={() => setForm(null)}
        />
      ) : null}
      {form?.kind === 'qr' && store ? <QrDialog title={store.Title} url={store.Url} onClose={() => setForm(null)} /> : null}
    </>
  )
}
