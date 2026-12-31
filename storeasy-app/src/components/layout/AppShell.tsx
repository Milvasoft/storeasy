import { useEffect, useRef, useState, type ReactNode } from 'react'
import { useLocation } from 'react-router-dom'
import { useQueryClient } from '@tanstack/react-query'
import { Menu as MenuIcon } from 'lucide-react'
import { EmailVerificationBanner } from '@/components/account/EmailVerificationBanner'
import { Banner } from '@/components/ui/Feedback'
import { Modal } from '@/components/ui/Modal'
import { Button, IconButton } from '@/components/ui/primitives'
import { TopProgress } from '@/components/ui/TopProgress'
import { useActivity } from '@/lib/activity/ActivityContext'
import { activeJobCount } from '@/lib/activity/hatState'
import { useIsCompact } from '@/lib/hooks/useIsCompact'
import { useOnlineStatus } from '@/lib/hooks/useOnlineStatus'
import { useT } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { navItemFor, navLabel } from '@/lib/nav/nav'
import { showToast } from '@/lib/toast/toast'
import { useDeployment } from '@/features/access/publicSettings'
import { TourProvider } from '@/features/tour/TourProvider'
import { NotificationBell } from './NotificationBell'
import { Sidebar } from './Sidebar'

/** The name of the open page in the slim bar. */
function PageName() {
  const t = useT()
  const { pathname } = useLocation()
  const { singleTeam } = useDeployment()
  const item = navItemFor(pathname, singleTeam)
  const name = item ? navLabel(item.key, t) : pathname.startsWith('/account') ? t.account.title : t.states.notFoundShort
  return (
    <p className="crumb m-0" data-testid="page-name">
      <b>{name}</b>
    </p>
  )
}

function LivePill() {
  const t = useT()
  const { state, connection } = useActivity()
  const count = activeJobCount(state)
  if (connection.state !== 'connected' || count === 0) {
    return null
  }
  return (
    <span className="livepill">
      <span className="dot" aria-hidden />
      <span className="max-sm:hidden">{interpolate(t.activity.runningJobs, { count })}</span>
      <span className="sm:hidden">{count}</span>
    </span>
  )
}

// Design 18.11: a strip above the content while offline; one info toast when the connection is back.
function OfflineBanner() {
  const t = useT()
  const online = useOnlineStatus()
  const queryClient = useQueryClient()
  const wasOffline = useRef(false)

  useEffect(() => {
    if (!online) {
      wasOffline.current = true
    } else if (wasOffline.current) {
      wasOffline.current = false
      showToast(t.states.backOnline, 'info')
      void queryClient.refetchQueries({ type: 'active' })
    }
  }, [online, queryClient, t.states.backOnline])

  if (online) {
    return null
  }
  return (
    <Banner
      tone="danger"
      role="alert"
      action={
        <Button size="sm" variant="inverse" onClick={() => void queryClient.refetchQueries({ type: 'active' })}>
          {t.states.retry}
        </Button>
      }
    >
      <b>{t.states.offlineTitle}</b> <span className="text-fg2">{t.states.offlineBanner}</span>
    </Banner>
  )
}

/**
 * The app shell (design 19 section 7): from 1024 px the menu on the left holds everything, the bell and the account
 * included, and the page starts at the top. Below, a slim bar (menu, page name, running jobs, bell) with the menu in a
 * drawer. The guided tour (its first visit invitation included) runs inside the shell.
 */
export function AppShell({ children }: { children: ReactNode }) {
  const t = useT()
  const compact = useIsCompact()
  const [drawerOpen, setDrawerOpen] = useState(false)
  const { pathname } = useLocation()

  useEffect(() => {
    setDrawerOpen(false)
  }, [pathname, compact])

  return (
    <TourProvider>
      <a href="#main" className="skip">
        {t.nav.skip}
      </a>
      <div className="flex min-h-full">
        {compact ? (
          <Modal
            open={drawerOpen}
            onClose={() => setDrawerOpen(false)}
            variant="drawer"
            side="left"
            bare
            label={t.nav.label}
            panelClassName="side !w-[300px] max-w-[85vw]"
          >
            <Sidebar onNavigate={() => setDrawerOpen(false)} />
          </Modal>
        ) : (
          <aside className="side sticky top-0 h-screen" aria-label={t.nav.label}>
            <Sidebar bell />
          </aside>
        )}
        <div className="flex min-w-0 flex-1 flex-col">
          {compact ? (
            <header className="bar" data-tour="topbar">
              <IconButton
                label={t.nav.openMenu}
                ghost
                aria-haspopup="dialog"
                aria-expanded={drawerOpen}
                onClick={() => setDrawerOpen(true)}
                data-tour="menu-button"
              >
                <MenuIcon aria-hidden />
              </IconButton>
              <PageName />
              <span className="ml-auto flex items-center gap-1.5">
                <LivePill />
                <NotificationBell />
              </span>
            </header>
          ) : null}
          <OfflineBanner />
          <EmailVerificationBanner />
          <main id="main" tabIndex={-1} className="content relative">
            <TopProgress />
            {children}
          </main>
        </div>
      </div>
    </TourProvider>
  )
}
