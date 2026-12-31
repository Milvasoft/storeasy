import { InfoTip } from '@/components/ui/InfoTip'
import { useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { Download, RotateCcw } from 'lucide-react'
import { Badge } from '@/components/ui/Badge'
import { Callout } from '@/components/ui/Feedback'
import { Modal } from '@/components/ui/Modal'
import { ScreenState } from '@/components/ui/ScreenState'
import { Button, Checkbox, Skeleton, Switch } from '@/components/ui/primitives'
import { useFormat } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { msApi } from './api'
import { useMs } from './i18n/useMs'
import { msKeys } from './keys'
import { savedDraftStateLabel, targetLabel } from './labels'
import { MsChangeKind, MsSavedDraftState, MsSubmissionTarget, type MsChangeInputDto, type MsSavedDraftDto } from './types'

// Re-creating a draft the API cannot edit anymore (changed or made in Partner Center): one plan that saves its content,
// deletes it and creates it again with the parts chosen here; and the saved drafts, from which a stopped re-creation goes
// on.

export interface RecreateTarget {
  Target: MsSubmissionTarget
  FlightId?: string | null
  AddonStoreId?: string | null
  savedDraftId?: number | null
}

type Part = 'Listings' | 'Images' | 'Pricing' | 'Metadata' | 'Packages'

// What a submission of each kind has: a flight only packages, an add-on no images and packages.
const PARTS_OF: Partial<Record<MsSubmissionTarget, Part[]>> = {
  [MsSubmissionTarget.App]: ['Listings', 'Images', 'Pricing', 'Metadata', 'Packages'],
  [MsSubmissionTarget.Flight]: ['Metadata', 'Packages'],
  [MsSubmissionTarget.Addon]: ['Listings', 'Pricing', 'Metadata'],
}

const ALL_PARTS: Record<Part, boolean> = { Listings: true, Images: true, Pricing: true, Metadata: true, Packages: true }

function PackageChoice({
  target,
  organizationId,
  storeAppId,
  removed,
  onChange,
}: {
  target: RecreateTarget
  organizationId: number
  storeAppId: number
  removed: string[]
  onChange: (removed: string[]) => void
}) {
  const t = useMs()
  const savedDraftId = target.savedDraftId ?? null
  const pending = useQuery({
    queryKey: msKeys.content(organizationId, storeAppId, target.FlightId ?? null, target.AddonStoreId ?? null),
    queryFn: () => msApi.content(organizationId, storeAppId, target),
    enabled: savedDraftId === null,
  })
  const saved = useQuery({
    queryKey: msKeys.savedDraft(organizationId, savedDraftId ?? 0),
    queryFn: () => msApi.savedDraft(organizationId, savedDraftId ?? 0),
    enabled: savedDraftId !== null,
  })
  const query = savedDraftId === null ? pending : saved
  const packages = (savedDraftId === null ? pending.data?.Packages : saved.data?.Content?.Packages) ?? []

  if (query.isLoading) {
    return <Skeleton className="h-10 w-full" />
  }
  if (query.isError) {
    return <ScreenState error={query.error} onRetry={() => void query.refetch()} />
  }
  return (
    <fieldset className="m-0 grid gap-2 border-0 p-0">
      <legend className="lbl mb-1 p-0">{t.recreate.remove}</legend>
      <p className="m-0 text-xs text-fg3">{packages.length === 0 ? t.recreate.removeNone : t.recreate.removeHint}</p>
      {packages.map((item) => {
        const name = item.FileName ?? ''
        return (
          <Checkbox
            key={item.Id ?? name}
            checked={removed.includes(name)}
            onChange={(checked) => onChange(checked ? [...removed, name] : removed.filter((other) => other !== name))}
          >
            <span className="mono break-all">{[name, item.Version, item.Architecture].filter(Boolean).join(' · ')}</span>
          </Checkbox>
        )
      })}
    </fieldset>
  )
}

/** Chooses what the new draft takes over; `onPlan` makes the plan, which shows the outcome before it is approved. */
export function RecreateDraftDialog({
  target,
  onClose,
  onPlan,
  organizationId,
  storeAppId,
}: {
  target: RecreateTarget | null
  onClose: () => void
  onPlan: (change: MsChangeInputDto) => void
  organizationId: number
  storeAppId: number
}) {
  const t = useMs()
  const [parts, setParts] = useState(ALL_PARTS)
  const [removed, setRemoved] = useState<string[]>([])
  const text: Record<Part, { label: string; hint: string }> = {
    Listings: { label: t.recreate.listings, hint: t.recreate.listingsHint },
    Images: { label: t.recreate.images, hint: t.recreate.imagesHint },
    Pricing: { label: t.recreate.pricing, hint: t.recreate.pricingHint },
    Metadata: { label: t.recreate.metadata, hint: t.recreate.metadataHint },
    Packages: { label: t.recreate.packages, hint: t.recreate.packagesHint },
  }

  const close = () => {
    setParts(ALL_PARTS)
    setRemoved([])
    onClose()
  }

  const plan = () => {
    if (!target) {
      return
    }
    onPlan({
      Kind: MsChangeKind.RecreateDraft,
      FlightId: target.FlightId ?? null,
      AddonStoreId: target.AddonStoreId ?? null,
      Recreate: { ...parts, RemovePackageFileNames: removed, SavedDraftId: target.savedDraftId ?? null },
    })
    close()
  }

  return (
    <Modal
      open={!!target}
      onClose={close}
      title={t.recreate.title}
      description={t.recreate.body}
      footer={
        <>
          <Button variant="ghost" onClick={close}>
            {t.recreate.close}
          </Button>
          <Button variant="primary" onClick={plan} data-tour="ms-recreate-plan">
            {t.recreate.plan}
          </Button>
        </>
      }
    >
      {target ? (
        <div className="grid gap-4">
          {target.savedDraftId ? <Callout tone="info">{interpolate(t.recreate.savedFrom, { id: target.savedDraftId })}</Callout> : null}
          <section className="grid gap-2" aria-label={t.recreate.parts}>
            <h3 className="lbl m-0">{t.recreate.parts}</h3>
            {(PARTS_OF[target.Target] ?? []).map((part) => (
              <div key={part} className="flex items-center justify-between gap-3 rounded-md bg-bg2 px-3 py-2">
                <span className="grid gap-0.5">
                  <span className="text-[13.5px] font-medium text-fg">{text[part].label}</span>
                  <span className="text-xs text-fg3">{text[part].hint}</span>
                </span>
                <Switch
                  checked={parts[part]}
                  label={text[part].label}
                  onChange={(checked) => setParts((current) => ({ ...current, [part]: checked }))}
                />
              </div>
            ))}
          </section>
          {target.Target !== MsSubmissionTarget.Addon ? (
            <PackageChoice
              target={target}
              organizationId={organizationId}
              storeAppId={storeAppId}
              removed={removed}
              onChange={setRemoved}
            />
          ) : null}
        </div>
      ) : null}
    </Modal>
  )
}

function downloadJson(fileName: string, text: string) {
  const url = URL.createObjectURL(new Blob([text], { type: 'application/json;charset=utf-8' }))
  const link = document.createElement('a')
  link.href = url
  link.download = fileName
  link.click()
  URL.revokeObjectURL(url)
}

/** The drafts storeasy saved before deleting them: how far each got, its content, and going on from it. */
export function SavedDrafts({
  organizationId,
  storeAppId,
  editor,
  onRecreate,
}: {
  organizationId: number
  storeAppId: number
  editor: boolean
  onRecreate: (target: RecreateTarget) => void
}) {
  const t = useMs()
  const format = useFormat()
  const drafts = useQuery({
    queryKey: msKeys.savedDrafts(organizationId, storeAppId),
    queryFn: () => msApi.savedDrafts(organizationId, storeAppId),
  })
  const download = useMutation({
    mutationFn: (draft: MsSavedDraftDto) => msApi.savedDraft(organizationId, draft.Id),
    onSuccess: (detail, draft) => downloadJson(`submission-${draft.OldSubmissionId ?? draft.Id}.json`, detail.Json ?? ''),
  })

  if (drafts.isError) {
    return <ScreenState error={drafts.error} onRetry={() => void drafts.refetch()} />
  }
  const list = drafts.data ?? []
  if (list.length === 0) {
    return null
  }
  return (
    <section className="card mt-4" aria-label={t.savedDrafts.title} data-tour="ms-saved-drafts">
      <div className="card-h">
        <span className="inline-flex min-w-0 items-center gap-1.5">
          <h3 className="h3">{t.savedDrafts.title}</h3>
          <InfoTip text={t.savedDrafts.lead} />
        </span>
      </div>
      <div className="card-b grid gap-3">
        <ul className="m-0 grid list-none gap-2 p-0">
          {list.map((draft) => {
            const name = interpolate(t.savedDrafts.name, { id: draft.OldSubmissionId ?? '-' })
            const done = draft.State === MsSavedDraftState.Completed
            return (
              <li key={draft.Id} className="flex flex-wrap items-center gap-3 rounded-md bg-bg2 px-3 py-2">
                <span className="grid min-w-0 flex-1 gap-0.5">
                  <span className="text-[13.5px] font-medium text-fg">{`${name} · ${targetLabel(draft.Target, t)}`}</span>
                  <span className="text-xs text-fg3">
                    {interpolate(t.savedDrafts.from, { number: draft.Id, date: format.dateTime(draft.SavedDate) })}
                  </span>
                </span>
                <Badge small tone={done ? 'success' : 'warning'}>
                  {savedDraftStateLabel(draft.State, t)}
                </Badge>
                {editor ? (
                  <span className="flex flex-wrap gap-2">
                    <Button
                      size="sm"
                      loading={download.isPending && download.variables?.Id === draft.Id}
                      aria-label={`${t.savedDrafts.download}: ${name}`}
                      onClick={() => download.mutate(draft)}
                    >
                      <Download aria-hidden />
                      {t.savedDrafts.download}
                    </Button>
                    {!done ? (
                      <Button
                        size="sm"
                        variant="primary"
                        aria-label={`${t.savedDrafts.resume}: ${name}`}
                        onClick={() =>
                          onRecreate({
                            Target: draft.Target,
                            FlightId: draft.FlightId ?? null,
                            AddonStoreId: draft.AddonStoreId ?? null,
                            savedDraftId: draft.Id,
                          })
                        }
                      >
                        <RotateCcw aria-hidden />
                        {t.savedDrafts.resume}
                      </Button>
                    ) : null}
                  </span>
                ) : null}
              </li>
            )
          })}
        </ul>
      </div>
    </section>
  )
}
