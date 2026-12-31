import type { ReactNode } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Eye } from 'lucide-react'
import { StoreTag, storeName } from '@/components/ui/Badge'
import { Banner } from '@/components/ui/Feedback'
import { ScreenState, StateView } from '@/components/ui/ScreenState'
import { PageSkeleton } from '@/components/ui/primitives'
import { appsApi } from '@/lib/api/endpoints'
import { OrgPermission, type StoreKind, type AppDetailDto, type AppStoreRecordDto } from '@/lib/api/types'
import { recordsOf } from '@/lib/apps/apps'
import { useT } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { useCurrentOrganization, useOrganization } from '@/lib/org/OrganizationContext'
import { queryKeys } from '@/lib/query/keys'
import { cn } from '@/lib/utils/cn'
import { useP2 } from './i18n/useP2'
import { AppFrame } from './AppFrame'
import { SUBS, type WorkspaceSection, type WorkspaceSub } from './appSections'
import { storeFromSlug, storeSlug } from './store'

// The workspace sections of an app (design 6.7): the app's frame (AppFrame: header, grouped menu) with the store picker,
// then the section for the selected store. The overview, builds, jobs and EAS belong to AppDetailPage, in the same frame.

export type { WorkspaceSection, WorkspaceSub } from './appSections'

export interface WorkspaceContext {
  app: AppDetailDto
  organizationId: number
  // The selected store and its record; null for app wide sections (answers, compliance, profile, assisted).
  store: StoreKind
  record: AppStoreRecordDto
  editor: boolean
  can: (permission: OrgPermission) => boolean
  // The query string to keep on links within the app ("?store=apple").
  storeQuery: string
}

interface AppWorkspaceProps {
  section: WorkspaceSection
  sub?: WorkspaceSub
  // Stores this screen works for; default every store of the app.
  stores?: StoreKind[]
  // App wide screens show no store picker.
  appWide?: boolean
  // The section's own sub rows in the menu, and the open one's name (Microsoft Store: they depend on the product).
  menuSubs?: (context: { organizationId: number; appId: number; record: AppStoreRecordDto; storeQuery: string }) => ReactNode
  subLabel?: string
  children: (context: WorkspaceContext) => ReactNode
}

export function AppWorkspace({ section, sub, stores, appWide, menuSubs, subLabel, children }: AppWorkspaceProps) {
  const base = useT()
  const t = useP2()
  const organization = useCurrentOrganization()
  const { can } = useOrganization()
  const { appId: rawId = '' } = useParams()
  const appId = Number(rawId)
  const [search] = useSearchParams()

  const app = useQuery({
    queryKey: queryKeys.apps.detail(organization.Id, appId),
    queryFn: () => appsApi.detail(organization.Id, appId),
    enabled: Number.isInteger(appId) && appId > 0,
  })

  if (app.isLoading || (!app.data && !app.isError)) {
    return <PageSkeleton />
  }
  if (app.isError || !app.data) {
    return (
      <ScreenState
        error={app.error}
        onRetry={() => void app.refetch()}
        back={
          <Link className="btn inv" to="/apps">
            {base.app.back}
          </Link>
        }
      />
    )
  }

  const data = app.data
  const records = recordsOf(data)
  const subItems = SUBS[section] ?? []
  const subItem = subItems.find((item) => item.key === sub)
  const supported = stores ?? subItem?.stores ?? records.map((record) => record.Store)
  const requested = storeFromSlug(search.get('store'))
  const record =
    records.find((item) => item.Store === requested) ?? records.find((item) => supported.includes(item.Store)) ?? records[0] ?? null
  const storeQuery = record ? `?store=${storeSlug(record.Store)}` : ''
  const editor = can(OrgPermission.EditContent)

  let body: ReactNode
  if (!record) {
    body = <StateView icon={<Eye aria-hidden />} title={interpolate(t.workspace.noRecord, { store: '-' })} />
  } else if (!appWide && !supported.includes(record.Store)) {
    body = (
      <StateView
        icon={<Eye aria-hidden />}
        title={interpolate(t.workspace.notForStore, { store: storeName(record.Store, base.enums.store) })}
      />
    )
  } else {
    body = children({ app: data, organizationId: organization.Id, store: record.Store, record, editor, can, storeQuery })
  }

  return (
    <AppFrame
      app={data}
      section={section}
      sub={sub}
      store={record?.Store ?? null}
      subs={record && menuSubs ? menuSubs({ organizationId: organization.Id, appId: data.Id, record, storeQuery }) : undefined}
      subLabel={subLabel}
      actions={
        !appWide && records.length > 0 ? (
          <div
            className="flex flex-wrap items-center gap-2 max-sm:w-full"
            role="group"
            aria-label={t.workspace.store}
            data-tour="app-store"
          >
            {records.map((item) => (
              <Link
                key={item.StoreAppId}
                to={`?store=${storeSlug(item.Store)}`}
                className={cn('chip', item.StoreAppId === record?.StoreAppId && 'on')}
                aria-current={item.StoreAppId === record?.StoreAppId ? 'true' : undefined}
              >
                <StoreTag store={item.Store} connectionId={item.StoreConnectionId} small />
              </Link>
            ))}
          </div>
        ) : undefined
      }
    >
      {!editor ? (
        <div className="mb-3">
          <Banner tone="info">{t.workspace.readOnly}</Banner>
        </div>
      ) : null}
      {body}
    </AppFrame>
  )
}
