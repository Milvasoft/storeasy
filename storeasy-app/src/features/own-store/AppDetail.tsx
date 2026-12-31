import { useState, type ReactNode } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { ExternalLink, MoreHorizontal, Package, Pencil, QrCode as QrIcon, RefreshCw, Trash2, Undo2 } from 'lucide-react'
import { Badge } from '@/components/ui/Badge'
import { useConfirm } from '@/components/ui/ConfirmProvider'
import { InfoTip } from '@/components/ui/InfoTip'
import { Menu, type MenuEntry } from '@/components/ui/Menu'
import { Modal } from '@/components/ui/Modal'
import { ScreenState } from '@/components/ui/ScreenState'
import { Button, CardSkeleton, IconButton } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { showToast } from '@/lib/toast/toast'
import { CopyButton } from '@/features/tokens/ShownOnce'
import { ownStoreApi, ownStoreKeys, useOwnStoreApp } from './api'
import { useOwnStoreText } from './i18n'
import { shortUrl, versionText, visibilityText, visibilityTone } from './labels'
import { PackageUpload } from './PackageUpload'
import { QrDialog } from './QrCode'
import { ReleaseForm } from './StoreForms'
import { StoreAppIcon } from './StoreAppIcon'
import { StorefrontVisibility, type StorefrontAppDto, type StorefrontPackageDto, type StorefrontReleaseDto } from './types'

// One app of the store in a drawer: its link, a new version, and the versions published so far.

export interface StoreRights {
  // EditContent, ReleaseTest and ReleaseProduction.
  edit: boolean
  upload: boolean
  publish: boolean
}

function Section({ title, info, children }: { title: string; info?: string; children: ReactNode }) {
  return (
    <section className="grid gap-2">
      <h3 className="m-0 flex items-center gap-1.5 text-[13.5px] font-semibold">
        {info ? <InfoTip text={info} /> : null}
        {title}
      </h3>
      {children}
    </section>
  )
}

function ShareBlock({ organizationId, app, rights }: { organizationId: number; app: StorefrontAppDto; rights: StoreRights }) {
  const t = useOwnStoreText()
  const { t: base } = useI18n()
  const confirm = useConfirm()
  const queryClient = useQueryClient()
  const [qr, setQr] = useState(false)
  const renew = useMutation({
    mutationFn: () => ownStoreApi.renewLink(organizationId, app.Id),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(t.detail.renewed, 'success')
      void queryClient.invalidateQueries({ queryKey: ownStoreKeys.all })
    },
    onError: (failure) => showToast(apiErrorMessage(failure, base.common.error), 'error'),
  })
  const askRenew = async () => {
    const ok = await confirm({
      title: t.detail.renewTitle,
      message: interpolate(t.detail.renewBody, { name: app.Name }),
      confirmLabel: t.detail.renew,
      danger: true,
    })
    if (ok) {
      renew.mutate()
    }
  }
  const audience = visibilityText(app.Visibility, t)
  return (
    <Section title={t.detail.share}>
      <div className="grid gap-3 rounded-md bg-bg2 p-3.5">
        <div className="grid gap-1">
          <span className="mono break-all text-[12.5px]">{shortUrl(app.Url)}</span>
          <span className="flex flex-wrap items-center gap-x-2 gap-y-1 text-xs text-fg2">
            <Badge small tone={visibilityTone(app.Visibility)}>
              {audience.label}
            </Badge>
            {app.Current ? audience.description : t.detail.pageNone}
          </span>
        </div>
        {app.Current ? (
          <span className="flex flex-wrap gap-1.5">
            <CopyButton value={app.Url} label={interpolate(t.detail.copyLink, { name: app.Name })} />
            <Button
              size="sm"
              aria-label={interpolate(t.detail.showQr, { name: app.Name })}
              data-tour="own-store-app-qr"
              onClick={() => setQr(true)}
            >
              <QrIcon aria-hidden />
              {t.store.qr}
            </Button>
            <a className="btn sm" href={app.Url} target="_blank" rel="noopener noreferrer">
              <ExternalLink aria-hidden />
              {t.detail.openPage}
            </a>
            {app.Visibility === StorefrontVisibility.Link && rights.edit ? (
              <Button size="sm" variant="ghost" loading={renew.isPending} data-tour="own-store-app-renew" onClick={() => void askRenew()}>
                <RefreshCw aria-hidden />
                {t.detail.renew}
              </Button>
            ) : null}
          </span>
        ) : null}
      </div>
      {qr ? <QrDialog title={app.Name} url={app.Url} onClose={() => setQr(false)} /> : null}
    </Section>
  )
}

function WaitingPackage({ item, onPublish }: { item: StorefrontPackageDto; onPublish?: () => void }) {
  const t = useOwnStoreText()
  const format = useFormat()
  const version = versionText(item)
  return (
    <li className="flex items-center gap-3 rounded-md bg-accent/10 p-3">
      <Package className="h-5 w-5 flex-none text-accent-text" aria-hidden />
      <span className="grid min-w-0 flex-1 gap-0.5">
        <span className="text-[13.5px] font-semibold">{version}</span>
        <span className="truncate text-xs text-fg2" title={item.FileName}>
          {format.bytes(item.Size)} · {format.relative(item.UploadedDate)}
        </span>
      </span>
      {onPublish ? (
        <Button
          size="sm"
          variant="primary"
          aria-label={interpolate(t.detail.publishLabel, { version })}
          data-tour="own-store-publish"
          onClick={onPublish}
        >
          {t.detail.publish}
        </Button>
      ) : null}
    </li>
  )
}

function ReleaseRow({
  organizationId,
  release,
  current,
  canPublish,
  onEditNotes,
}: {
  organizationId: number
  release: StorefrontReleaseDto
  // The version visitors get now.
  current?: StorefrontReleaseDto | null
  canPublish: boolean
  onEditNotes: () => void
}) {
  const t = useOwnStoreText()
  const { t: base } = useI18n()
  const format = useFormat()
  const confirm = useConfirm()
  const queryClient = useQueryClient()
  const version = versionText(release)
  const done = (message: string) => {
    showToast(message, 'success')
    void queryClient.invalidateQueries({ queryKey: ownStoreKeys.all })
  }
  const failed = (failure: unknown) => showToast(apiErrorMessage(failure, base.common.error), 'error')
  const offer = useMutation({
    mutationFn: () => ownStoreApi.updateRelease(organizationId, release.Id, { MakeCurrent: true }),
    meta: { silentError: true },
    onSuccess: () => done(interpolate(t.detail.madeCurrent, { version })),
    onError: failed,
  })
  const remove = useMutation({
    mutationFn: () => ownStoreApi.removeRelease(organizationId, release.Id),
    meta: { silentError: true },
    onSuccess: () => done(interpolate(t.detail.versionRemoved, { version })),
    onError: failed,
  })
  const askOffer = async () => {
    const back = current != null && current.VersionCode > release.VersionCode
    const ok = await confirm({
      title: interpolate(back ? t.detail.makeCurrentTitle : t.detail.makeCurrentTitleNewer, { version }),
      message: back ? t.detail.makeCurrentBody : t.detail.makeCurrentBodyNewer,
      confirmLabel: t.detail.makeCurrent,
    })
    if (ok) {
      offer.mutate()
    }
  }
  const askRemove = async () => {
    const ok = await confirm({
      title: interpolate(t.detail.removeVersionTitle, { version }),
      message: release.IsCurrent ? t.detail.removeCurrentBody : t.detail.removeVersionBody,
      confirmLabel: t.detail.removeVersion,
      danger: true,
    })
    if (ok) {
      remove.mutate()
    }
  }
  const entries: MenuEntry[] = [
    ...(release.IsCurrent
      ? []
      : [{ key: 'offer', label: t.detail.makeCurrent, icon: <Undo2 aria-hidden />, onSelect: () => void askOffer() }]),
    { key: 'notes', label: t.detail.editNotes, icon: <Pencil aria-hidden />, onSelect: onEditNotes },
    { key: 'remove', label: t.detail.removeVersion, icon: <Trash2 aria-hidden />, danger: true, onSelect: () => void askRemove() },
  ]
  return (
    <li className="grid gap-1.5 rounded-md bg-bg2 p-3" aria-label={version}>
      <div className="flex items-center gap-2">
        <span className="text-[13.5px] font-semibold">{version}</span>
        {release.IsCurrent ? (
          <Badge small tone="success">
            {t.detail.current}
          </Badge>
        ) : null}
        {canPublish ? (
          <span className="-my-1 ml-auto">
            <Menu
              label={interpolate(t.detail.actions, { version })}
              trigger={
                <IconButton
                  size="sm"
                  ghost
                  label={interpolate(t.detail.actions, { version })}
                  disabled={offer.isPending || remove.isPending}
                >
                  <MoreHorizontal aria-hidden />
                </IconButton>
              }
              entries={entries}
            />
          </span>
        ) : null}
      </div>
      <span className="text-xs text-fg2">
        {format.date(release.PublishedDate)} · {format.bytes(release.Size)} ·{' '}
        {interpolate(t.detail.downloads, { count: format.number(release.Downloads) })}
      </span>
      {release.Notes ? <p className="m-0 whitespace-pre-line text-[13px] text-fg2 [overflow-wrap:anywhere]">{release.Notes}</p> : null}
    </li>
  )
}

export function AppDetail({
  organizationId,
  storefrontAppId,
  name,
  rights,
  onEdit,
  onClose,
}: {
  organizationId: number
  storefrontAppId: number
  // Shown while the details load.
  name?: string
  rights: StoreRights
  onEdit: (app: StorefrontAppDto) => void
  onClose: () => void
}) {
  const t = useOwnStoreText()
  const { t: base } = useI18n()
  const confirm = useConfirm()
  const queryClient = useQueryClient()
  const detail = useOwnStoreApp(organizationId, storefrontAppId)
  const [form, setForm] = useState<{ package: StorefrontPackageDto } | { release: StorefrontReleaseDto } | null>(null)
  const data = detail.data
  const app = data?.App
  const remove = useMutation({
    mutationFn: () => ownStoreApi.removeApp(organizationId, storefrontAppId),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(interpolate(t.detail.removed, { name: app?.Name ?? '' }), 'success')
      onClose()
      void queryClient.invalidateQueries({ queryKey: ownStoreKeys.all })
    },
    onError: (failure) => showToast(apiErrorMessage(failure, base.common.error), 'error'),
  })
  const askRemove = async () => {
    const ok = await confirm({
      title: interpolate(t.detail.removeTitle, { name: app?.Name ?? '' }),
      message: t.detail.removeBody,
      confirmLabel: t.detail.remove,
      danger: true,
    })
    if (ok) {
      remove.mutate()
    }
  }
  const packages = data?.Packages ?? []
  const releases = data?.Releases ?? []

  return (
    <>
      <Modal
        open
        variant="drawer"
        title={app?.Name ?? name ?? t.title}
        onClose={onClose}
        footer={
          app && (rights.publish || rights.edit) ? (
            <>
              {rights.publish ? (
                <Button variant="ghost" loading={remove.isPending} data-tour="own-store-app-remove" onClick={() => void askRemove()}>
                  {t.detail.remove}
                </Button>
              ) : null}
              {rights.edit ? (
                <Button data-tour="own-store-app-edit" onClick={() => onEdit(app)}>
                  <Pencil aria-hidden />
                  {t.detail.edit}
                </Button>
              ) : null}
            </>
          ) : undefined
        }
      >
        {detail.isLoading ? (
          <CardSkeleton count={2} />
        ) : detail.isError || !data || !app ? (
          <ScreenState error={detail.error} onRetry={() => void detail.refetch()} />
        ) : (
          <div className="grid grid-cols-1 gap-6">
            <div className="flex items-center gap-3.5">
              <StoreAppIcon name={app.Name} slug={app.Slug} url={app.IconUrl} className="l" />
              <div className="grid min-w-0 gap-0.5">
                {app.Summary ? <span className="text-[13.5px]">{app.Summary}</span> : null}
                {app.PackageName ? <span className="mono break-all text-xs text-fg3">{app.PackageName}</span> : null}
              </div>
            </div>
            <Section title={t.detail.upload} info={t.detail.uploadInfo}>
              {packages.length > 0 ? (
                <ul className="m-0 grid list-none gap-2 p-0" aria-label={t.detail.ready}>
                  {packages.map((item) => (
                    <WaitingPackage
                      key={item.SessionId}
                      item={item}
                      onPublish={rights.publish ? () => setForm({ package: item }) : undefined}
                    />
                  ))}
                </ul>
              ) : null}
              {rights.upload ? (
                <div data-tour="own-store-upload">
                  <PackageUpload
                    organizationId={organizationId}
                    appId={app.AppId}
                    knownSessionIds={[...packages, ...releases].map((item) => item.SessionId)}
                  />
                </div>
              ) : (
                <p className="m-0 text-xs text-fg3">{t.detail.uploadNoPermission}</p>
              )}
            </Section>
            <ShareBlock organizationId={organizationId} app={app} rights={rights} />
            <Section title={t.detail.versions}>
              {releases.length === 0 ? (
                <p className="m-0 text-[13px] text-fg3">{t.detail.noVersions}</p>
              ) : (
                <ul className="m-0 grid list-none gap-2 p-0">
                  {releases.map((release) => (
                    <ReleaseRow
                      key={release.Id}
                      organizationId={organizationId}
                      release={release}
                      current={app.Current}
                      canPublish={rights.publish}
                      onEditNotes={() => setForm({ release })}
                    />
                  ))}
                </ul>
              )}
            </Section>
          </div>
        )}
      </Modal>
      {form && app ? <ReleaseForm organizationId={organizationId} app={app} target={form} onClose={() => setForm(null)} /> : null}
    </>
  )
}
