import type { ReactNode } from 'react'
import { useParams, useSearchParams } from 'react-router-dom'
import { useMutation, useQuery } from '@tanstack/react-query'
import { ChevronDown, CircleCheck, Download } from 'lucide-react'
import { Callout } from '@/components/ui/Feedback'
import { Button } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { useAuth } from '@/lib/auth/AuthContext'
import { useFormat } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { ownStoreKeys, storePagesApi } from './api'
import { useOwnStoreText } from './i18n'
import { androidVersion, deviceOf, startDownload, versionText } from './labels'
import { QrCode } from './QrCode'
import { StoreAppIcon } from './StoreAppIcon'
import { StoreLoading, StoreShell, StoreUnavailable, useDocumentTitle } from './StoreShell'
import { StorefrontVisibility, type StorefrontPageAppDetailDto } from './types'

function Block({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="grid gap-2.5">
      <h2 className="m-0 text-balance font-display text-[20px] font-bold leading-tight">{title}</h2>
      {children}
    </section>
  )
}

/** A part that opens on a tap; the browser's own disclosure, so it works by keyboard and is found by "find in page". */
function Disclosure({ title, open, children }: { title: string; open?: boolean; children: ReactNode }) {
  return (
    <details className="group rounded-lg bg-surface" open={open}>
      <summary className="flex min-h-[52px] cursor-pointer list-none items-center gap-3 rounded-lg px-4 text-[15px] font-semibold [&::-webkit-details-marker]:hidden">
        <span className="flex-1">{title}</span>
        <ChevronDown className="h-5 w-5 flex-none text-fg3 transition-transform duration-1 group-open:rotate-180" aria-hidden />
      </summary>
      <div className="px-4 pb-4">{children}</div>
    </details>
  )
}

function Facts({ app }: { app: StorefrontPageAppDetailDto }) {
  const t = useOwnStoreText()
  const format = useFormat()
  const android = androidVersion(app.MinSdk)
  const facts = [
    { label: t.page.version, value: versionText(app) },
    { label: t.page.size, value: format.bytes(app.Size) },
    ...(android ? [{ label: t.page.android, value: interpolate(t.page.androidMin, { version: android }) }] : []),
    { label: t.page.updated, value: format.date(app.PublishedDate) },
  ]
  return (
    <dl className="m-0 grid grid-cols-2 gap-x-6 gap-y-3.5 sm:grid-cols-4">
      {facts.map((fact) => (
        <div key={fact.label} className="grid content-start gap-0.5">
          <dt className="text-[13px] text-fg3">{fact.label}</dt>
          <dd className="m-0 text-[15px] font-semibold tabular-nums">{fact.value}</dd>
        </div>
      ))}
    </dl>
  )
}

function AppView({
  store,
  slug,
  shareKey,
  app,
}: {
  store: string
  slug: string
  shareKey: string | null
  app: StorefrontPageAppDetailDto
}) {
  const t = useOwnStoreText()
  const format = useFormat()
  const device = deviceOf(navigator.userAgent)
  const download = useMutation({
    mutationFn: () => storePagesApi.download(store, slug, shareKey),
    meta: { silentError: true },
    onSuccess: (file) => startDownload(file.Url),
  })
  const [latest, ...older] = app.Releases
  const button = (
    <Button
      variant={device === 'other' ? 'outline' : 'primary'}
      size="lg"
      className="w-full"
      loading={download.isPending}
      aria-label={interpolate(t.page.downloadLabel, { name: app.Name, size: format.bytes(app.Size) })}
      data-tour="store-app-download"
      onClick={() => download.mutate()}
    >
      <Download aria-hidden />
      {device === 'other' ? t.page.desktopDownload : t.page.download}
    </Button>
  )
  const result = (
    <div role="status">
      {download.isSuccess ? (
        <div className="flex gap-3 rounded-lg bg-success/10 p-4">
          <CircleCheck className="mt-0.5 h-5 w-5 flex-none text-success" aria-hidden />
          <div className="grid gap-0.5">
            <b className="text-[15px]">{t.page.started}</b>
            <span className="text-[14px] text-fg2">{t.page.startedBody}</span>
          </div>
        </div>
      ) : download.isError ? (
        <Callout tone="danger">{apiErrorMessage(download.error, t.page.failed)}</Callout>
      ) : null}
    </div>
  )

  return (
    <div className="grid grid-cols-1 gap-9 lg:grid-cols-[minmax(0,1fr)_300px] lg:gap-14">
      <div className="grid min-w-0 grid-cols-1 content-start gap-9">
        <div className="grid gap-6">
          <div className="flex items-center gap-4 sm:gap-6">
            <StoreAppIcon
              name={app.Name}
              slug={app.Slug}
              url={app.IconUrl}
              className="!h-[88px] !w-[88px] !rounded-[22px] !text-[36px] sm:!h-[112px] sm:!w-[112px] sm:!rounded-[28px]"
            />
            <div className="grid min-w-0 gap-1.5">
              <h1 className="m-0 text-balance font-display text-[28px] font-extrabold leading-[1.1] [overflow-wrap:anywhere] sm:text-[40px]">
                {app.Name}
              </h1>
              {app.Summary ? <p className="m-0 text-[15px] text-fg2 sm:text-[17px]">{app.Summary}</p> : null}
            </div>
          </div>
          {device === 'apple' ? <Callout tone="warning">{t.page.apple}</Callout> : null}
          {device === 'android' ? (
            <div className="grid gap-3">
              {button}
              {result}
            </div>
          ) : null}
          <Facts app={app} />
          {app.Visibility !== StorefrontVisibility.Public ? (
            <p className="m-0 text-[13px] text-fg3">
              {app.Visibility === StorefrontVisibility.Link ? t.page.linkOnly : t.page.membersOnly}
            </p>
          ) : null}
        </div>

        {app.Screenshots.length > 0 ? (
          <section aria-label={t.page.screenshots}>
            <ul
              className="-mx-4 my-0 flex list-none snap-x snap-mandatory scroll-px-4 gap-3 overflow-x-auto px-4 pb-2 sm:mx-0 sm:scroll-px-0 sm:px-0"
              tabIndex={0}
              aria-label={t.page.screenshots}
            >
              {app.Screenshots.map((url, index) => (
                <li key={url} className="flex-none snap-start">
                  <img
                    src={url}
                    alt={interpolate(t.page.screenshotAlt, { name: app.Name, number: index + 1 })}
                    loading={index > 2 ? 'lazy' : undefined}
                    className="h-[380px] w-auto max-w-[80vw] rounded-lg bg-surface object-contain sm:h-[440px]"
                  />
                </li>
              ))}
            </ul>
          </section>
        ) : null}

        <Block title={interpolate(t.page.whatsNew, { version: versionText(app) })}>
          <p className="m-0 max-w-[68ch] whitespace-pre-line text-[15px] text-fg2 [overflow-wrap:anywhere]">
            {latest?.Notes || t.page.noNotes}
          </p>
        </Block>

        {app.Description ? (
          <Block title={t.page.about}>
            <p className="m-0 max-w-[68ch] whitespace-pre-line text-[15px] text-fg2 [overflow-wrap:anywhere]">{app.Description}</p>
          </Block>
        ) : null}

        <div className="grid gap-3">
          <Disclosure key={download.isSuccess ? 'open' : 'closed'} title={t.page.help} open={download.isSuccess}>
            <ol className="m-0 grid list-decimal gap-2 pl-5 text-[15px] text-fg2">
              {t.page.helpSteps.map((step) => (
                <li key={step}>{step}</li>
              ))}
            </ol>
            <p className="mb-0 mt-3 text-[14px] text-fg3">{t.page.helpBlocked}</p>
          </Disclosure>
          {older.length > 0 ? (
            <Disclosure title={t.page.older}>
              <ul className="m-0 grid list-none gap-4 p-0">
                {older.map((release, index) => (
                  <li key={`${release.PublishedDate}-${index}`} className="grid gap-0.5 text-[14px]">
                    <span>
                      <b>{release.VersionName}</b> <span className="text-fg3">· {format.date(release.PublishedDate)}</span>
                    </span>
                    {release.Notes ? <span className="whitespace-pre-line text-fg2 [overflow-wrap:anywhere]">{release.Notes}</span> : null}
                  </li>
                ))}
              </ul>
            </Disclosure>
          ) : null}
          <Disclosure title={t.page.technical}>
            <dl className="m-0 grid gap-3 text-[13px]">
              {[
                { label: t.page.packageName, value: app.PackageName },
                { label: t.page.versionCode, value: String(app.VersionCode) },
                { label: t.page.checksum, value: app.Sha256 },
                ...(app.Signer ? [{ label: t.page.signer, value: app.Signer }] : []),
              ].map((item) => (
                <div key={item.label} className="grid gap-0.5">
                  <dt className="text-fg3">{item.label}</dt>
                  <dd className="mono m-0 break-all text-fg2">{item.value}</dd>
                </div>
              ))}
            </dl>
          </Disclosure>
        </div>
      </div>

      {device !== 'android' ? (
        <aside className="order-first grid content-start gap-4 lg:order-none">
          <div className="grid gap-4 rounded-lg bg-surface p-5 max-lg:hidden">
            <div className="grid gap-1">
              <h2 className="m-0 text-[16px] font-semibold">{t.page.desktopTitle}</h2>
              <p className="m-0 text-[13.5px] text-fg2">{t.page.desktopBody}</p>
            </div>
            <QrCode url={window.location.href} className="h-auto w-full rounded-md" />
          </div>
          {device === 'other' ? (
            <>
              {button}
              {result}
            </>
          ) : null}
        </aside>
      ) : null}
    </div>
  )
}

/** /store/:store/:app: the page of one app, where the package is downloaded. */
export function StoreAppPage() {
  const t = useOwnStoreText()
  const { store = '', app: slug = '' } = useParams()
  const [params] = useSearchParams()
  const shareKey = params.get('key')
  const { status } = useAuth()
  const page = useQuery({
    queryKey: ownStoreKeys.pageApp(store, slug, shareKey, status === 'authed'),
    queryFn: () => storePagesApi.app(store, slug, shareKey),
    enabled: status !== 'loading',
    retry: false,
  })
  const app = page.data
  useDocumentTitle(app ? interpolate(t.page.documentTitle, { name: app.Name }) : undefined)
  if (page.isError) {
    return <StoreUnavailable store={store} error={page.error} onRetry={() => void page.refetch()} />
  }
  if (!app) {
    return <StoreLoading store={store} />
  }
  return (
    <StoreShell store={store} title={app.StoreTitle} logoUrl={app.StoreLogoUrl} linked={app.IsStoreListed}>
      <AppView store={store} slug={slug} shareKey={shareKey} app={app} />
    </StoreShell>
  )
}
