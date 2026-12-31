import { useMemo, useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Callout } from '@/components/ui/Feedback'
import { FormDrawer } from '@/components/ui/FormDrawer'
import { InfoTip } from '@/components/ui/InfoTip'
import { ScreenState } from '@/components/ui/ScreenState'
import { CardSkeleton, Checkbox, Field, Input } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { showToast } from '@/lib/toast/toast'
import { registryLabel } from '@/features/registries/rules'
import { marketingApi, marketingKeys, useMarketingParts } from './api'
import { useMarketingText } from './i18n'
import { siteHost } from './labels'
import { MarketingPartKind, type MarketingPart, type MarketingPartDto } from './types'

// Puts apps, sites and packages together as one project, in a drawer.

const GROUPS = [
  ['Apps', MarketingPartKind.App],
  ['Sites', MarketingPartKind.Site],
  ['PackageGroups', MarketingPartKind.PackageGroup],
  ['Packages', MarketingPartKind.Package],
] as const

const SEARCH_FROM = 9

const idOf = (part: MarketingPart) => `${part.Kind}-${part.Id}`

export function ProjectForm({
  organizationId,
  project,
  start,
  onClose,
}: {
  organizationId: number
  // The project to change; without one a new project is made.
  project?: { id: number; name: string }
  // The part a new project starts with.
  start?: { name: string; part: MarketingPart }
  onClose: () => void
}) {
  const t = useMarketingText()
  const { t: base, lang } = useI18n()
  const queryClient = useQueryClient()
  const parts = useMarketingParts(organizationId)
  const [name, setName] = useState(project?.name ?? start?.name ?? '')
  // null until something is ticked: the parts of the project as they are.
  const [picked, setPicked] = useState<ReadonlySet<string> | null>(start ? new Set([idOf(start.part)]) : null)
  const [search, setSearch] = useState('')
  const [tried, setTried] = useState(false)
  const all = useMemo(() => parts.data?.Parts ?? [], [parts.data])
  const selected = picked ?? new Set(project ? all.filter((part) => part.ProjectId === project.id).map(idOf) : [])
  const chosen = all.filter((part) => selected.has(idOf(part)))
  const query = search.trim().toLocaleLowerCase(lang)
  const describe = (part: MarketingPartDto) => (part.Url ? siteHost(part.Url) : part.Registry != null ? registryLabel(part.Registry) : '')
  const matches = (part: MarketingPartDto) => `${part.Name} ${describe(part)}`.toLocaleLowerCase(lang).includes(query)
  const otherProject = (part: MarketingPartDto) =>
    part.ProjectId != null && part.ProjectId !== project?.id
      ? parts.data?.Projects.find((item) => item.Id === part.ProjectId)?.Name
      : undefined

  const save = useMutation({
    mutationFn: () =>
      marketingApi.saveProject(organizationId, {
        ProjectId: project?.id,
        Name: name.trim(),
        Parts: chosen.map(({ Kind, Id }) => ({ Kind, Id })),
      }),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(t.projectForm.saved, 'success')
      void queryClient.invalidateQueries({ queryKey: marketingKeys.all })
      onClose()
    },
  })

  const toggle = (part: MarketingPartDto, on: boolean) => {
    const next = new Set(selected)
    if (on) {
      next.add(idOf(part))
      // The first part names a project that has no name yet.
      if (!name.trim()) {
        setName(part.Name)
      }
    } else {
      next.delete(idOf(part))
    }
    setPicked(next)
  }

  const groups = GROUPS.map(([label, kind]) => ({ label, items: all.filter((part) => part.Kind === kind && matches(part)) })).filter(
    (group) => group.items.length > 0,
  )

  return (
    <FormDrawer
      title={project ? t.projectForm.editTitle : t.projectForm.addTitle}
      description={t.projectForm.description}
      tour="marketing-project"
      saving={save.isPending}
      saveLabel={t.projectForm.save}
      error={save.isError ? apiErrorMessage(save.error, base.common.error) : null}
      onSubmit={() => {
        setTried(true)
        if (name.trim() && chosen.length > 0) {
          save.mutate()
        }
      }}
      onClose={onClose}
    >
      <Field label={t.projectForm.name} error={tried && !name.trim() ? t.required : undefined}>
        <Input
          maxLength={200}
          autoComplete="off"
          value={name}
          data-tour="marketing-project-name"
          onChange={(event) => setName(event.target.value)}
        />
      </Field>
      <div className="grid gap-2">
        <div className="flex items-center gap-1.5 text-[13px] font-medium">
          <InfoTip text={t.projectForm.partsInfo} />
          {t.projectForm.parts}
          <span className="ml-auto text-xs font-normal tabular-nums text-fg3" aria-live="polite">
            {interpolate(t.projectForm.picked, { count: chosen.length })}
          </span>
        </div>
        {parts.isLoading ? (
          <CardSkeleton count={1} />
        ) : parts.isError ? (
          <ScreenState error={parts.error} onRetry={() => void parts.refetch()} />
        ) : (
          <>
            {all.length >= SEARCH_FROM ? (
              <Input
                type="search"
                autoComplete="off"
                value={search}
                aria-label={t.projectForm.search}
                placeholder={t.projectForm.search}
                data-tour="marketing-project-search"
                onChange={(event) => setSearch(event.target.value)}
              />
            ) : null}
            {groups.map((group) => (
              <div key={group.label} role="group" aria-label={t.projectForm.groups[group.label]} className="grid gap-1">
                <span className="mt-1 text-xs text-fg2">{t.projectForm.groups[group.label]}</span>
                {group.items.map((part) => {
                  const other = otherProject(part)
                  const detail = describe(part)
                  return (
                    <Checkbox
                      key={idOf(part)}
                      checked={selected.has(idOf(part))}
                      className="w-full rounded-sm bg-bg2/70 px-3 py-2.5 transition-colors duration-150 hover:bg-bg2"
                      onChange={(on) => toggle(part, on)}
                    >
                      <span className="grid gap-0.5">
                        <span className="break-words text-fg">{part.Name}</span>
                        {detail || other ? (
                          <span className="text-xs text-fg3">
                            {[detail, other ? interpolate(t.projectForm.inProject, { name: other }) : ''].filter(Boolean).join(' · ')}
                          </span>
                        ) : null}
                      </span>
                    </Checkbox>
                  )
                })}
              </div>
            ))}
            {all.length > 0 && groups.length === 0 ? <p className="m-0 text-xs text-fg3">{t.projectForm.noMatch}</p> : null}
          </>
        )}
        {tried && chosen.length === 0 && !parts.isLoading ? (
          <div role="alert">
            <Callout tone="danger">{t.projectForm.partsRequired}</Callout>
          </div>
        ) : null}
      </div>
    </FormDrawer>
  )
}
