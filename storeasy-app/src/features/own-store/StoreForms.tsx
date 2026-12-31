import { useId, useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { FormDrawer } from '@/components/ui/FormDrawer'
import { InfoTip } from '@/components/ui/InfoTip'
import { Select } from '@/components/ui/Select'
import { Field, Input, RadioGroup, Switch, Textarea } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { showToast } from '@/lib/toast/toast'
import { ownStoreApi, ownStoreKeys } from './api'
import { useOwnStoreText } from './i18n'
import { isSlug, slugOf, versionText, VISIBILITIES, visibilityText } from './labels'
import { IconField, ScreenshotsField, type IconChoice, type StoreImage } from './StoreImages'
import {
  STOREFRONT_LIMITS,
  StorefrontVisibility,
  type StorefrontAppDto,
  type StorefrontDto,
  type StorefrontPackageDto,
  type StorefrontReleaseDto,
} from './types'

// The forms of the own store, each in a drawer: the store itself, the page of an app, and the notes of a version.

/** Creates the store, or changes its name, address, description and whether visitors may open it. */
export function StoreForm({
  organizationId,
  organizationName,
  store,
  suggestedSlug,
  onClose,
}: {
  organizationId: number
  organizationName: string
  store: StorefrontDto | null
  suggestedSlug?: string | null
  onClose: () => void
}) {
  const t = useOwnStoreText()
  const { t: base } = useI18n()
  const queryClient = useQueryClient()
  const openId = useId()
  const [title, setTitle] = useState(store?.Title ?? organizationName)
  const [slug, setSlug] = useState(store?.Slug ?? suggestedSlug ?? slugOf(organizationName))
  const [description, setDescription] = useState(store?.Description ?? '')
  const [isOpen, setIsOpen] = useState(store?.IsOpen ?? true)
  const [tried, setTried] = useState(false)
  const slugWrong = !isSlug(slug.trim())
  const save = useMutation({
    mutationFn: () =>
      ownStoreApi.save(organizationId, { Slug: slug.trim(), Title: title.trim(), Description: description.trim(), IsOpen: isOpen }),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(store ? t.storeForm.saved : t.storeForm.created, 'success')
      void queryClient.invalidateQueries({ queryKey: ownStoreKeys.all })
      onClose()
    },
  })
  return (
    <FormDrawer
      title={store ? t.storeForm.editTitle : t.storeForm.createTitle}
      tour="own-store-form"
      saving={save.isPending}
      saveLabel={store ? t.storeForm.save : t.storeForm.create}
      error={save.isError ? apiErrorMessage(save.error, base.common.error) : null}
      onSubmit={() => {
        setTried(true)
        if (title.trim() && !slugWrong) {
          save.mutate()
        }
      }}
      onClose={onClose}
    >
      <Field label={t.storeForm.name} info={t.storeForm.nameInfo} error={tried && !title.trim() ? t.required : undefined}>
        <Input
          autoComplete="off"
          value={title}
          maxLength={STOREFRONT_LIMITS.title}
          data-tour="own-store-form-name"
          onChange={(event) => setTitle(event.target.value)}
        />
      </Field>
      <Field
        label={t.storeForm.address}
        info={t.storeForm.addressInfo}
        hint={store && slug.trim() !== store.Slug ? t.storeForm.changeWarning : `/store/${slug.trim() || '…'}`}
        error={tried && slugWrong ? t.storeForm.addressInvalid : undefined}
      >
        <Input
          mono
          autoComplete="off"
          autoCapitalize="none"
          spellCheck={false}
          value={slug}
          maxLength={STOREFRONT_LIMITS.slugMax}
          data-tour="own-store-form-address"
          onChange={(event) => setSlug(event.target.value.toLowerCase())}
        />
      </Field>
      <Field label={t.storeForm.description} info={t.storeForm.descriptionInfo} optional>
        <Textarea
          rows={3}
          value={description}
          maxLength={STOREFRONT_LIMITS.text}
          data-tour="own-store-form-description"
          onChange={(event) => setDescription(event.target.value)}
        />
      </Field>
      <div className="flex items-center gap-2 rounded-sm bg-bg2 px-3 py-3">
        <InfoTip text={t.storeForm.openInfo} />
        <span id={openId} className="flex-1 text-[13.5px] font-medium">
          {t.storeForm.openLabel}
        </span>
        <Switch checked={isOpen} label={t.storeForm.openLabel} onChange={setIsOpen} />
      </div>
    </FormDrawer>
  )
}

const NEW_APP = 0

/** Adds an app to the store, or changes its page. */
export function AppForm({
  organizationId,
  app,
  choices,
  onSaved,
  onClose,
}: {
  organizationId: number
  app?: StorefrontAppDto
  // The apps of the organization that are not in the store yet.
  choices: Array<{ id: number; name: string }>
  onSaved: (app: StorefrontAppDto) => void
  onClose: () => void
}) {
  const t = useOwnStoreText()
  const { t: base } = useI18n()
  const queryClient = useQueryClient()
  const visibilityId = useId()
  const [appId, setAppId] = useState(NEW_APP)
  const [name, setName] = useState(app?.Name ?? '')
  const [summary, setSummary] = useState(app?.Summary ?? '')
  const [description, setDescription] = useState(app?.Description ?? '')
  const [visibility, setVisibility] = useState<StorefrontVisibility>(app?.Visibility ?? StorefrontVisibility.Public)
  const [icon, setIcon] = useState<IconChoice>({ image: null, removed: false })
  const [screenshots, setScreenshots] = useState<StoreImage[]>(
    () => app?.Screenshots.map((image) => ({ assetId: image.AssetId, url: image.Url })) ?? [],
  )
  const [iconBusy, setIconBusy] = useState(false)
  const [screenshotsBusy, setScreenshotsBusy] = useState(false)
  const [tried, setTried] = useState(false)
  const save = useMutation({
    mutationFn: () =>
      ownStoreApi.saveApp(organizationId, {
        StorefrontAppId: app?.Id,
        AppId: app || appId === NEW_APP ? undefined : appId,
        Name: name.trim(),
        Summary: summary.trim(),
        Description: description.trim(),
        Visibility: visibility,
        IconAssetId: icon.image?.assetId,
        RemoveIcon: icon.removed,
        ScreenshotAssetIds: screenshots.map((image) => image.assetId),
      }),
    meta: { silentError: true },
    onSuccess: (saved) => {
      showToast(app ? t.appForm.saved : t.appForm.added, 'success')
      void queryClient.invalidateQueries({ queryKey: ownStoreKeys.all })
      // A new app is in the app pickers from now on.
      void queryClient.invalidateQueries({ queryKey: ['apps'] })
      onSaved(saved)
    },
  })

  // The picked app's name fills the field, unless another name was typed.
  const pick = (id: number) => {
    const previous = choices.find((choice) => choice.id === appId)?.name ?? ''
    setAppId(id)
    if (!name.trim() || name === previous) {
      setName(choices.find((choice) => choice.id === id)?.name ?? '')
    }
  }

  return (
    <FormDrawer
      title={app ? t.appForm.editTitle : t.appForm.addTitle}
      tour="own-store-app"
      saving={save.isPending || iconBusy || screenshotsBusy}
      saveLabel={app ? t.appForm.save : t.appForm.add}
      error={save.isError ? apiErrorMessage(save.error, base.common.error) : null}
      onSubmit={() => {
        setTried(true)
        if (name.trim()) {
          save.mutate()
        }
      }}
      onClose={onClose}
    >
      {!app && choices.length > 0 ? (
        <Field label={t.appForm.source} info={t.appForm.sourceInfo}>
          <Select<number>
            value={appId}
            options={[{ value: NEW_APP, label: t.appForm.newApp }, ...choices.map((choice) => ({ value: choice.id, label: choice.name }))]}
            onChange={pick}
          />
        </Field>
      ) : null}
      <Field label={t.appForm.name} error={tried && !name.trim() ? t.required : undefined}>
        <Input
          autoComplete="off"
          value={name}
          maxLength={STOREFRONT_LIMITS.title}
          data-tour="own-store-app-name"
          onChange={(event) => setName(event.target.value)}
        />
      </Field>
      <Field
        label={t.appForm.summary}
        info={t.appForm.summaryInfo}
        counter={{ value: summary.length, max: STOREFRONT_LIMITS.summary }}
        optional
      >
        <Input
          autoComplete="off"
          value={summary}
          maxLength={STOREFRONT_LIMITS.summary}
          data-tour="own-store-app-summary"
          onChange={(event) => setSummary(event.target.value)}
        />
      </Field>
      <div className="fld">
        <span className="lbl" id={visibilityId}>
          {t.visibility.label}
        </span>
        <div className="rounded-sm bg-bg2 px-3 py-1.5">
          <RadioGroup
            name="own-store-visibility"
            label={t.visibility.label}
            value={visibility}
            options={VISIBILITIES.map((value) => ({ value, ...visibilityText(value, t) }))}
            onChange={setVisibility}
          />
        </div>
      </div>
      <IconField
        organizationId={organizationId}
        name={name}
        slug={app?.Slug ?? ''}
        savedUrl={app?.IconUrl}
        hasOwnIcon={app?.HasOwnIcon ?? false}
        value={icon}
        onChange={setIcon}
        onBusy={setIconBusy}
      />
      <ScreenshotsField
        organizationId={organizationId}
        images={screenshots}
        onChange={(update) => setScreenshots(update)}
        onBusy={setScreenshotsBusy}
      />
      <Field label={t.appForm.description} optional>
        <Textarea
          rows={6}
          value={description}
          maxLength={STOREFRONT_LIMITS.text}
          data-tour="own-store-app-description"
          onChange={(event) => setDescription(event.target.value)}
        />
      </Field>
    </FormDrawer>
  )
}

/** Publishes an uploaded package, or changes the notes of a published version. */
export function ReleaseForm({
  organizationId,
  app,
  target,
  onClose,
}: {
  organizationId: number
  app: StorefrontAppDto
  target: { package: StorefrontPackageDto } | { release: StorefrontReleaseDto }
  onClose: () => void
}) {
  const t = useOwnStoreText()
  const { t: base } = useI18n()
  const format = useFormat()
  const queryClient = useQueryClient()
  const release = 'release' in target ? target.release : null
  const source = 'release' in target ? target.release : target.package
  const version = versionText(source)
  const [notes, setNotes] = useState(release?.Notes ?? '')
  const save = useMutation({
    mutationFn: () =>
      release
        ? ownStoreApi.updateRelease(organizationId, release.Id, { Notes: notes.trim(), MakeCurrent: false })
        : ownStoreApi.publish(organizationId, app.Id, source.SessionId, notes.trim()),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(release ? t.publishForm.saved : interpolate(t.publishForm.published, { version }), 'success')
      void queryClient.invalidateQueries({ queryKey: ownStoreKeys.all })
      onClose()
    },
  })
  return (
    <FormDrawer
      title={interpolate(release ? t.publishForm.editTitle : t.publishForm.title, { version })}
      description={interpolate(t.publishForm.description, { name: app.Name, size: format.bytes(source.Size) })}
      tour="own-store-release"
      saving={save.isPending}
      saveLabel={release ? t.publishForm.save : t.publishForm.publish}
      error={save.isError ? apiErrorMessage(save.error, base.common.error) : null}
      onSubmit={() => save.mutate()}
      onClose={onClose}
    >
      <Field label={t.publishForm.notes} info={t.publishForm.notesInfo} optional>
        <Textarea
          rows={7}
          value={notes}
          maxLength={STOREFRONT_LIMITS.text}
          placeholder={t.publishForm.notesPlaceholder}
          data-tour="own-store-release-notes"
          onChange={(event) => setNotes(event.target.value)}
        />
      </Field>
      {!release ? (
        <p className="m-0 text-[13px] text-fg2">{interpolate(t.publishForm.who, { audience: visibilityText(app.Visibility, t).label })}</p>
      ) : null}
    </FormDrawer>
  )
}
