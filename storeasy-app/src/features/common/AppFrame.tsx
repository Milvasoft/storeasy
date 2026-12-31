import { useCallback, useEffect, useId, useRef, useState, type FocusEvent, type MouseEvent, type ReactNode } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { ArrowLeft, ChevronsUpDown } from 'lucide-react'
import { AppAvatar } from '@/components/apps/AppAvatar'
import type { AppDetailDto, StoreKind } from '@/lib/api/types'
import { recordsOf } from '@/lib/apps/apps'
import { PageTitleContext } from '@/components/ui/primitives'
import { useFeature } from '@/lib/features/FeatureFlagsContext'
import { useT } from '@/lib/i18n/I18nContext'
import { cn } from '@/lib/utils/cn'
import { shownGroups, storeForSection, SUBS, type AppSection, type AppTab, type WorkspaceSub } from './appSections'
import { useP2 } from './i18n/useP2'
import { storeSlug } from './store'

const TABS: AppSection[] = ['overview', 'builds', 'jobs', 'eas'] satisfies AppTab[]

// Every section is its own route, so the frame is drawn anew when a row is chosen. This remembers that the choice came
// from the menu, and which page it left: the frame of the next page then gives focus back to the menu instead of leaving
// it on the page's body.
let leftFrom: string | null = null

export interface SubLink {
  key: string
  label: string
  to: string
  on: boolean
  tour: string
}

/** The indented rows under the open section. */
export function SubLinks({ items, label }: { items: SubLink[]; label: string }) {
  return (
    <ul className="subnav-s" aria-label={label}>
      {items.map((item) => (
        <li key={item.key}>
          <Link to={item.to} className={cn(item.on && 'on')} aria-current={item.on ? 'page' : undefined} data-tour={item.tour}>
            {item.label}
          </Link>
        </li>
      ))}
    </ul>
  )
}

function sectionLabel(key: AppSection, t: ReturnType<typeof useP2>, base: ReturnType<typeof useT>): string {
  if (key === 'eas') {
    return 'EAS'
  }
  return key === 'overview' || key === 'builds' || key === 'jobs' ? base.app[key] : t.workspace[key]
}

interface AppMenuProps {
  app: AppDetailDto
  section: AppSection
  sub?: WorkspaceSub
  // The selected store; its ?store= goes along on every link of a workspace section.
  store: StoreKind | null
  // Sub rows the section brings itself (Microsoft Store: they depend on the product), with the open one's name.
  subs?: ReactNode
  subLabel?: string
}

/**
 * The app's menu: its sections in named groups, the open section's sub parts indented under it. From 1180 px it stands on
 * the left of the page; below, the same list opens under a button that names the open section.
 */
function AppMenu({ app, section, sub, store, subs, subLabel }: AppMenuProps) {
  const base = useT()
  const t = useP2()
  const easEnabled = useFeature('EasBuilds')
  const { pathname } = useLocation()
  const [open, setOpen] = useState(false)
  const id = useId()
  const navRef = useRef<HTMLElement>(null)
  const buttonRef = useRef<HTMLButtonElement>(null)
  const listRef = useRef<HTMLDivElement>(null)

  const stores = recordsOf(app).map((record) => record.Store)
  const groups = shownGroups(stores, easEnabled)
  const labelOf = (key: AppSection) => sectionLabel(key, t, base)
  const query = (target: StoreKind | null) => (target === null ? '' : `?store=${storeSlug(target)}`)
  const subItems = (SUBS[section] ?? []).filter((item) => store === null || item.stores.includes(store))
  // One sub part is the section itself; it needs no row of its own.
  const rows = subItems.length > 1 ? subItems : []
  const current = groups.flatMap((group) => group.items).find((item) => item.key === section)
  const CurrentIcon = current?.icon
  const currentSub = subLabel ?? (rows.some((item) => item.key === sub) && sub ? t.sub[sub] : null)

  useEffect(() => {
    const list = listRef.current
    const row = list?.querySelector<HTMLElement>('[aria-current="page"]')
    if (list && row) {
      // The open section is in view in a list taller than the window; the page itself never moves.
      const top = row.getBoundingClientRect().top - list.getBoundingClientRect().top
      if (top < 0 || top > list.clientHeight - row.clientHeight) {
        list.scrollTop += top - list.clientHeight / 2
      }
    }
    if (leftFrom !== null && leftFrom !== pathname) {
      leftFrom = null
      const button = buttonRef.current
      const target = button && getComputedStyle(button).display !== 'none' ? button : row
      target?.focus({ preventScroll: true })
    }
  }, [pathname, open])

  useEffect(() => {
    if (!open) {
      return
    }
    const onPointerDown = (event: PointerEvent) => {
      if (!navRef.current?.contains(event.target as Node)) {
        setOpen(false)
      }
    }
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.stopPropagation()
        setOpen(false)
        buttonRef.current?.focus()
      }
    }
    document.addEventListener('pointerdown', onPointerDown)
    document.addEventListener('keydown', onKeyDown)
    return () => {
      document.removeEventListener('pointerdown', onPointerDown)
      document.removeEventListener('keydown', onKeyDown)
    }
  }, [open])

  const onChoose = (event: MouseEvent<HTMLElement>) => {
    const link = (event.target as Element).closest('a')
    // A new tab or window leaves this page, and its menu, as they are.
    if (!link || event.metaKey || event.ctrlKey || event.shiftKey || event.button !== 0) {
      return
    }
    setOpen(false)
    if (new URL(link.href).pathname === pathname) {
      buttonRef.current?.focus()
    } else {
      leftFrom = pathname
    }
  }

  const onBlur = (event: FocusEvent<HTMLElement>) => {
    if (open && event.relatedTarget && !event.currentTarget.contains(event.relatedTarget)) {
      setOpen(false)
    }
  }

  return (
    <nav ref={navRef} className={cn('subnav', open && 'open')} aria-label={t.workspace.sections} data-tour="app-tabs" onBlur={onBlur}>
      <button
        ref={buttonRef}
        type="button"
        className="subnav-t"
        aria-expanded={open}
        aria-controls={`${id}-list`}
        data-tour="app-menu"
        onClick={() => setOpen((value) => !value)}
      >
        {CurrentIcon ? <CurrentIcon aria-hidden /> : null}
        <span className="sr-only">{t.workspace.sections}: </span>
        <span className="min-w-0 flex-1 truncate">
          {current ? labelOf(current.key) : null}
          {currentSub ? <span className="font-normal text-fg2"> · {currentSub}</span> : null}
        </span>
        <ChevronsUpDown aria-hidden />
      </button>
      <div ref={listRef} id={`${id}-list`} className="subnav-l" onClick={onChoose}>
        {groups.map((group) => (
          <div key={group.key} className="subnav-g" role="group" aria-labelledby={`${id}-${group.key}`}>
            <span id={`${id}-${group.key}`} className="nav-g">
              {t.workspace.groups[group.key]}
            </span>
            {group.items.map((item) => {
              const Icon = item.icon
              const on = item.key === section
              const nested = on && (subs || rows.length > 0)
              const to = TABS.includes(item.key)
                ? `/apps/${app.Id}${item.path ? `/${item.path}` : ''}`
                : `/apps/${app.Id}/${item.path}${query(storeForSection(item, stores, store))}`
              return (
                <div key={item.key} className="contents">
                  <Link
                    to={to}
                    className={cn('nav-i', on && 'on')}
                    aria-current={on ? (nested ? 'true' : 'page') : undefined}
                    data-tour={item.tour}
                  >
                    <Icon aria-hidden />
                    <span className="min-w-0 truncate">{labelOf(item.key)}</span>
                    {item.key === 'builds' ? <span className="cnt">{(app.Builds ?? []).length}</span> : null}
                  </Link>
                  {nested
                    ? (subs ?? (
                        <SubLinks
                          label={labelOf(item.key)}
                          items={rows.map((row) => ({
                            key: row.key,
                            label: t.sub[row.key],
                            to: `/apps/${app.Id}/${row.path}${query(store)}`,
                            on: row.key === sub,
                            tour: row.tour,
                          }))}
                        />
                      ))
                    : null}
                </div>
              )
            })}
          </div>
        ))}
      </div>
    </nav>
  )
}

interface AppFrameProps extends AppMenuProps {
  // Next to the app's name (hidden, muted) and under it (its stores).
  badges?: ReactNode
  meta?: ReactNode
  // The right end of the header: the app's actions, or the section's store picker.
  actions?: ReactNode
  children: ReactNode
}

/**
 * The frame every screen of one app stands in: the way back, the app's icon and name with its actions on one line, the
 * grouped menu, and the section. The page's h1 is the section's own title; only the overview is named after the app.
 */
export function AppFrame({ badges, meta, actions, children, ...menu }: AppFrameProps) {
  const base = useT()
  const { app, section } = menu
  const t = useP2()
  const [titles, setTitles] = useState(0)
  const report = useCallback((present: boolean) => setTitles((count) => count + (present ? 1 : -1)), [])
  // Until the section draws its own title (it loads, or it could not), the frame names it.
  const pending = section !== 'overview' && titles === 0
  return (
    <>
      <header className="app-h" data-tour="app-header">
        <Link className="ib ghost" to="/apps" aria-label={base.app.back} title={base.app.back} data-tour="app-back">
          <ArrowLeft aria-hidden />
        </Link>
        <AppAvatar app={app} size="m" />
        <div className="min-w-0 flex-1">
          <div className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
            {section === 'overview' ? (
              <h1 className="pg-t min-w-0">{app.Name}</h1>
            ) : (
              <p className="m-0 min-w-0 truncate text-[15px] font-semibold">{app.Name}</p>
            )}
            {badges}
          </div>
          {meta}
        </div>
        {actions}
      </header>
      <div className="app-b">
        <AppMenu {...menu} />
        <div className="min-w-0">
          {pending ? (
            <div className="pg-h">
              <h1 className="pg-t">
                {menu.subLabel ?? (menu.sub && menu.sub !== 'performance' ? t.sub[menu.sub] : sectionLabel(section, t, base))}
              </h1>
            </div>
          ) : null}
          <PageTitleContext.Provider value={report}>{children}</PageTitleContext.Provider>
        </div>
      </div>
    </>
  )
}
