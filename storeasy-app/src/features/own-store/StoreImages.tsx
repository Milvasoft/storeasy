import { useEffect, useId, useRef, useState } from 'react'
import { ArrowLeft, ArrowRight, ImagePlus, X } from 'lucide-react'
import { InfoTip } from '@/components/ui/InfoTip'
import { Button, IconButton, Spinner } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { AssetPurpose } from '@/lib/api/types'
import { ASSET_MAX_BYTES, uploadAsset, UploadAbortedError } from '@/lib/assets/upload'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { useOwnStoreText } from './i18n'
import { StoreAppIcon } from './StoreAppIcon'
import { STOREFRONT_LIMITS } from './types'

// The pictures of an app page. A picked file uploads right away and shows itself from the browser; it reaches the page
// when the form is saved.

const EXTENSIONS = ['.png', '.jpg', '.jpeg', '.webp']
const ICON_MAX_BYTES = 2 * 1024 * 1024

export interface StoreImage {
  assetId: number
  url: string
}

function useImageUpload(organizationId: number, maxBytes: number) {
  const { t: base } = useI18n()
  const format = useFormat()
  const [pending, setPending] = useState(0)
  const [error, setError] = useState<string | null>(null)
  const controller = useRef(new AbortController())
  const previews = useRef<string[]>([])

  useEffect(() => {
    // Strict mode runs the cleanup once before the form is really open.
    controller.current = new AbortController()
    const urls = previews.current
    return () => {
      controller.current.abort()
      urls.forEach((url) => URL.revokeObjectURL(url))
      urls.length = 0
    }
  }, [])

  const upload = async (file: File): Promise<StoreImage | null> => {
    setError(null)
    if (!EXTENSIONS.some((extension) => file.name.toLowerCase().endsWith(extension))) {
      setError(interpolate(base.upload.rejectedType, { name: file.name }))
      return null
    }
    if (file.size > maxBytes) {
      setError(interpolate(base.upload.rejectedSize, { name: file.name, max: format.bytes(maxBytes) }))
      return null
    }
    setPending((count) => count + 1)
    try {
      const asset = await uploadAsset(organizationId, file, AssetPurpose.StorefrontImage, { signal: controller.current.signal })
      const url = URL.createObjectURL(file)
      previews.current.push(url)
      return { assetId: asset.Id, url }
    } catch (failure) {
      if (!(failure instanceof UploadAbortedError)) {
        setError(`${file.name}: ${apiErrorMessage(failure, base.upload.failed)}`)
      }
      return null
    } finally {
      setPending((count) => count - 1)
    }
  }

  return { upload, pending, error }
}

export interface IconChoice {
  // The newly uploaded icon.
  image: StoreImage | null
  removed: boolean
}

export function IconField({
  organizationId,
  name,
  slug,
  savedUrl,
  hasOwnIcon,
  value,
  onChange,
  onBusy,
}: {
  organizationId: number
  name: string
  slug: string
  savedUrl?: string | null
  hasOwnIcon: boolean
  value: IconChoice
  onChange: (value: IconChoice) => void
  onBusy: (busy: boolean) => void
}) {
  const t = useOwnStoreText()
  const inputId = useId()
  const { upload, pending, error } = useImageUpload(organizationId, ICON_MAX_BYTES)
  const input = useRef<HTMLInputElement>(null)
  const own = value.image != null || (hasOwnIcon && !value.removed)

  const take = async (file: File | undefined) => {
    if (!file) {
      return
    }
    onBusy(true)
    const image = await upload(file)
    onBusy(false)
    if (image) {
      onChange({ image, removed: false })
    }
  }

  return (
    <div className="fld">
      <span className="lbl">
        <InfoTip text={t.appForm.iconInfo} />
        <label htmlFor={inputId}>{t.appForm.icon}</label>
      </span>
      <div className="flex items-center gap-3">
        <span className="relative inline-grid">
          <StoreAppIcon
            name={name}
            slug={slug || name}
            url={value.image?.url ?? (value.removed ? null : savedUrl)}
            className={pending ? 'l opacity-40' : 'l'}
          />
          {pending ? (
            <span className="absolute inset-0 grid place-items-center">
              <Spinner size={20} />
            </span>
          ) : null}
        </span>
        <div className="grid gap-1.5">
          <span className="flex flex-wrap gap-1.5">
            <Button size="sm" disabled={pending > 0} data-tour="own-store-app-icon" onClick={() => input.current?.click()}>
              {own ? t.appForm.iconChange : t.appForm.iconUpload}
            </Button>
            {own ? (
              <Button size="sm" variant="ghost" onClick={() => onChange({ image: null, removed: hasOwnIcon })}>
                {t.appForm.iconRemove}
              </Button>
            ) : null}
          </span>
          <span className="text-xs text-fg3">{t.appForm.iconHint}</span>
        </div>
        <input
          ref={input}
          id={inputId}
          type="file"
          tabIndex={-1}
          className="sr-only"
          accept={EXTENSIONS.join(',')}
          onChange={(event) => {
            void take(event.target.files?.[0])
            event.target.value = ''
          }}
        />
      </div>
      {error ? (
        <span className="err-t" role="alert">
          {error}
        </span>
      ) : null}
    </div>
  )
}

export function ScreenshotsField({
  organizationId,
  images,
  onChange,
  onBusy,
}: {
  organizationId: number
  images: StoreImage[]
  onChange: (update: (images: StoreImage[]) => StoreImage[]) => void
  onBusy: (busy: boolean) => void
}) {
  const t = useOwnStoreText()
  const labelId = useId()
  const { upload, pending, error } = useImageUpload(organizationId, ASSET_MAX_BYTES[AssetPurpose.StorefrontImage])
  const input = useRef<HTMLInputElement>(null)
  const room = STOREFRONT_LIMITS.screenshots - images.length - pending

  const take = async (files: File[]) => {
    onBusy(true)
    // One after the other: they land in the order they were picked.
    for (const file of files.slice(0, room)) {
      const image = await upload(file)
      if (image) {
        onChange((current) => [...current, image])
      }
    }
    onBusy(false)
  }

  const move = (index: number, by: number) =>
    onChange((current) => {
      const next = [...current]
      const [image] = next.splice(index, 1)
      next.splice(index + by, 0, image)
      return next
    })

  return (
    <div className="fld" role="group" aria-labelledby={labelId}>
      <span className="lbl">
        <InfoTip text={interpolate(t.appForm.screenshotsInfo, { max: STOREFRONT_LIMITS.screenshots })} />
        <span id={labelId}>{t.appForm.screenshots}</span>
        <span className="cnt">
          {images.length} / {STOREFRONT_LIMITS.screenshots}
        </span>
      </span>
      <ul className="m-0 grid list-none grid-cols-3 gap-2 p-0">
        {images.map((image, index) => (
          <li key={image.assetId} className="grid gap-1">
            <img
              src={image.url}
              alt={interpolate(t.appForm.screenshotAlt, { number: index + 1 })}
              className="aspect-[9/16] w-full rounded-sm bg-bg2 object-contain"
            />
            <span className="flex justify-between">
              <IconButton
                size="sm"
                ghost
                label={interpolate(t.appForm.moveLeft, { number: index + 1 })}
                disabled={index === 0}
                onClick={() => move(index, -1)}
              >
                <ArrowLeft aria-hidden />
              </IconButton>
              <IconButton
                size="sm"
                ghost
                label={interpolate(t.appForm.removeScreenshot, { number: index + 1 })}
                onClick={() => onChange((current) => current.filter((item) => item !== image))}
              >
                <X aria-hidden />
              </IconButton>
              <IconButton
                size="sm"
                ghost
                label={interpolate(t.appForm.moveRight, { number: index + 1 })}
                disabled={index === images.length - 1}
                onClick={() => move(index, 1)}
              >
                <ArrowRight aria-hidden />
              </IconButton>
            </span>
          </li>
        ))}
        {pending ? (
          <li className="grid aspect-[9/16] place-items-center rounded-sm bg-bg2">
            <Spinner size={20} />
          </li>
        ) : null}
        {room > 0 && !pending ? (
          <li>
            <button
              type="button"
              className="grid aspect-[9/16] w-full cursor-pointer place-content-center justify-items-center gap-2 rounded-sm border-0 bg-bg2 p-2 text-center text-xs text-fg2 transition-colors duration-1 hover:bg-fg/10 hover:text-fg"
              data-tour="own-store-app-screenshot"
              onClick={() => input.current?.click()}
            >
              <ImagePlus className="h-5 w-5" aria-hidden />
              {t.appForm.screenshotUpload}
            </button>
          </li>
        ) : null}
      </ul>
      <input
        ref={input}
        type="file"
        multiple
        tabIndex={-1}
        aria-label={t.appForm.screenshotUpload}
        className="sr-only"
        accept={EXTENSIONS.join(',')}
        onChange={(event) => {
          void take(Array.from(event.target.files ?? []))
          event.target.value = ''
        }}
      />
      {error ? (
        <span className="err-t" role="alert">
          {error}
        </span>
      ) : (
        <span className="text-xs text-fg3">{t.appForm.screenshotHint}</span>
      )}
    </div>
  )
}
