import { Link, useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { OrgAvatar } from '@/components/org/OrgAvatar'
import { Badge } from '@/components/ui/Badge'
import { Callout } from '@/components/ui/Feedback'
import { useAuth } from '@/lib/auth/AuthContext'
import { useFormat } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { ownStoreKeys, storePagesApi } from './api'
import { useOwnStoreText } from './i18n'
import { androidVersion, visibilityText } from './labels'
import { StoreAppIcon } from './StoreAppIcon'
import { StoreLoading, StoreShell, StoreUnavailable, useDocumentTitle } from './StoreShell'
import { StorefrontVisibility, type StorefrontPageAppDto } from './types'

function AppRow({ store, app }: { store: string; app: StorefrontPageAppDto }) {
  const t = useOwnStoreText()
  const format = useFormat()
  const android = androidVersion(app.MinSdk)
  return (
    <li className="relative flex items-center gap-4 rounded-lg bg-surface p-4 transition-colors duration-1 focus-within:bg-bg2 hover:bg-bg2">
      <StoreAppIcon name={app.Name} slug={app.Slug} url={app.IconUrl} className="l" />
      <span className="grid min-w-0 flex-1 gap-0.5">
        <Link
          to={`/store/${store}/${app.Slug}`}
          className="truncate text-[16px] font-semibold text-fg no-underline after:absolute after:inset-0 after:rounded-lg after:content-['']"
        >
          {app.Name}
        </Link>
        {app.Summary ? <span className="line-clamp-2 text-[13.5px] text-fg2">{app.Summary}</span> : null}
        <span className="flex flex-wrap items-center gap-x-1.5 text-xs text-fg3">
          {[app.VersionName, format.bytes(app.Size), android ? `Android ${interpolate(t.page.androidMin, { version: android })}` : null]
            .filter(Boolean)
            .join(' · ')}
          {app.Visibility === StorefrontVisibility.Members ? <Badge small>{visibilityText(app.Visibility, t).label}</Badge> : null}
        </span>
      </span>
    </li>
  )
}

/** /store/:store: the apps of an organization's own store, for whoever opens its address. */
export function StorePage() {
  const t = useOwnStoreText()
  const { store = '' } = useParams()
  const { status } = useAuth()
  const page = useQuery({
    queryKey: ownStoreKeys.page(store, status === 'authed'),
    queryFn: () => storePagesApi.store(store),
    enabled: status !== 'loading',
    retry: false,
  })
  const data = page.data
  useDocumentTitle(data?.Title)
  if (page.isError) {
    return <StoreUnavailable store={store} error={page.error} onRetry={() => void page.refetch()} />
  }
  if (!data) {
    return <StoreLoading store={store} />
  }
  return (
    <StoreShell store={store}>
      <div className="grid grid-cols-1 gap-7">
        <div className="grid gap-3">
          <OrgAvatar name={data.Title} logoUrl={data.LogoUrl} className="!h-14 !w-14 !rounded-lg !text-[22px]" />
          <h1 className="m-0 text-balance font-display text-[34px] font-extrabold leading-[1.1] sm:text-[44px]">{data.Title}</h1>
          {data.Description ? (
            <p className="m-0 max-w-[60ch] whitespace-pre-line text-[16px] text-fg2 [overflow-wrap:anywhere]">{data.Description}</p>
          ) : null}
        </div>
        {!data.IsOpen ? <Callout tone="info">{t.page.closedNotice}</Callout> : null}
        {data.Apps.length === 0 ? (
          <p className="m-0 text-[15px] text-fg2">{t.page.noApps}</p>
        ) : (
          <ul className="m-0 grid list-none gap-3 p-0 md:grid-cols-2" aria-label={t.page.appsLabel}>
            {data.Apps.map((app) => (
              <AppRow key={app.Slug} store={store} app={app} />
            ))}
          </ul>
        )}
      </div>
    </StoreShell>
  )
}
