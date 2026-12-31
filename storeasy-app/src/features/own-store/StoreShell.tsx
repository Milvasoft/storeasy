import { useEffect, useState, type ReactNode } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { PackageSearch } from 'lucide-react'
import { LanguageSwitcher } from '@/components/common/LanguageSwitcher'
import { OrgAvatar } from '@/components/org/OrgAvatar'
import { ScreenState } from '@/components/ui/ScreenState'
import { SpinnerCenter } from '@/components/ui/primitives'
import { SOURCE_URL } from '@/config'
import { apiStatus } from '@/lib/api/http'
import { useAuth } from '@/lib/auth/AuthContext'
import { useOwnStoreText } from './i18n'

// The frame of the pages visitors open: the store's own name and logo on top, no storeasy menu.

/** The tab title while the page is open. */
export function useDocumentTitle(title: string | undefined): void {
  const [previous] = useState(() => document.title)
  useEffect(() => {
    if (title) {
      document.title = title
    }
    return () => {
      document.title = previous
    }
  }, [title, previous])
}

export function StoreShell({
  store,
  title,
  logoUrl,
  linked,
  children,
}: {
  store: string
  title?: string
  logoUrl?: string | null
  // Whether the store's list may be opened from here.
  linked?: boolean
  children: ReactNode
}) {
  const t = useOwnStoreText()
  const brand = title ? (
    <>
      <OrgAvatar name={title} logoUrl={logoUrl} className="!h-8 !w-8" />
      <span className="truncate text-[15px] font-semibold">{title}</span>
    </>
  ) : null
  return (
    <div className="flex min-h-full flex-col bg-bg">
      {brand ? (
        <header className="mx-auto flex h-16 w-full max-w-[1120px] flex-none items-center gap-3 px-4 sm:px-6">
          {linked ? (
            <Link to={`/store/${store}`} className="flex min-h-[44px] min-w-0 items-center gap-2.5 text-fg no-underline">
              {brand}
            </Link>
          ) : (
            <span className="flex min-w-0 items-center gap-2.5">{brand}</span>
          )}
        </header>
      ) : null}
      <main className={`mx-auto w-full max-w-[1120px] flex-1 px-4 pb-16 sm:px-6 ${brand ? 'pt-2 sm:pt-6' : 'pt-8 sm:pt-14'}`}>
        {children}
      </main>
      <footer className="mx-auto flex w-full max-w-[1120px] flex-wrap items-center justify-between gap-3 px-4 pb-6 text-xs text-fg3 sm:px-6">
        <span>
          {t.page.madeWith}{' '}
          <a href={SOURCE_URL} target="_blank" rel="noopener noreferrer" className="underline underline-offset-2 hover:text-fg">
            storeasy
          </a>
        </span>
        <LanguageSwitcher />
      </footer>
    </div>
  )
}

/** A page that did not open: what it could be, and the way in for a member; another failure offers to try again. */
export function StoreUnavailable({ store, error, onRetry }: { store: string; error: unknown; onRetry: () => void }) {
  const t = useOwnStoreText()
  const { status } = useAuth()
  const location = useLocation()
  if (apiStatus(error) !== 404) {
    return (
      <StoreShell store={store}>
        <ScreenState error={error} onRetry={onRetry} />
      </StoreShell>
    )
  }
  return (
    <StoreShell store={store}>
      <div className="mx-auto grid max-w-[440px] justify-items-center gap-4 pt-[12vh] text-center">
        <PackageSearch className="h-9 w-9 text-fg3" aria-hidden />
        <h1 className="h2">{t.page.notFoundTitle}</h1>
        <p className="m-0 text-[15px] text-fg2">{t.page.notFoundBody}</p>
        {status === 'guest' ? (
          <Link className="btn lg" to={`/login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`}>
            {t.page.signIn}
          </Link>
        ) : null}
      </div>
    </StoreShell>
  )
}

export function StoreLoading({ store }: { store: string }) {
  const t = useOwnStoreText()
  return (
    <StoreShell store={store}>
      <SpinnerCenter label={t.page.loading} />
    </StoreShell>
  )
}
