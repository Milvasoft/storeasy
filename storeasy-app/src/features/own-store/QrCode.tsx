import { useMemo } from 'react'
import qrcode from 'qrcode-generator'
import { Modal } from '@/components/ui/Modal'
import { interpolate } from '@/lib/i18n/interpolate'
import { useOwnStoreText } from './i18n'
import { shortUrl } from './labels'

// The quiet zone a camera needs around the code, in modules.
const QUIET = 3

/** The QR code of an address, drawn here (no service gets the address). Always dark on white: cameras need the contrast. */
export function QrCode({ url, className }: { url: string; className?: string }) {
  const t = useOwnStoreText()
  const { size, path } = useMemo(() => {
    const code = qrcode(0, 'M')
    code.addData(url)
    code.make()
    const count = code.getModuleCount()
    let modules = ''
    for (let row = 0; row < count; row++) {
      for (let column = 0; column < count; column++) {
        if (code.isDark(row, column)) {
          modules += `M${column + QUIET} ${row + QUIET}h1v1h-1z`
        }
      }
    }
    return { size: count + QUIET * 2, path: modules }
  }, [url])
  return (
    <svg
      role="img"
      aria-label={interpolate(t.qr.alt, { url: shortUrl(url) })}
      viewBox={`0 0 ${size} ${size}`}
      shapeRendering="crispEdges"
      className={className}
    >
      <rect width={size} height={size} fill="#ffffff" />
      <path d={path} fill="#0a0a0b" />
    </svg>
  )
}

export function QrDialog({ title, url, onClose }: { title: string; url: string; onClose: () => void }) {
  const t = useOwnStoreText()
  return (
    <Modal open size="sm" title={title} description={t.qr.hint} onClose={onClose}>
      <div className="grid justify-items-center gap-3 pb-2">
        <QrCode url={url} className="h-auto w-full max-w-[260px] rounded-md" />
        <span className="mono max-w-full break-all text-center text-xs text-fg2">{shortUrl(url)}</span>
      </div>
    </Modal>
  )
}
