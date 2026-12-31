import { useState } from 'react'
import { appColor } from '@/lib/apps/apps'
import { cn } from '@/lib/utils/cn'

function hash(text: string): number {
  return Array.from(text).reduce((sum, letter) => (sum * 31 + letter.charCodeAt(0)) % 100_003, 7)
}

/** The app's icon at any size, else its first letter on a color that stays the same for its address. */
export function StoreAppIcon({ name, slug, url, className }: { name: string; slug: string; url?: string | null; className?: string }) {
  const [broken, setBroken] = useState<string | null>(null)
  if (url && broken !== url) {
    return <img className={cn('aic object-cover', className)} src={url} alt="" width={96} height={96} onError={() => setBroken(url)} />
  }
  return (
    <span className={cn('aic', className)} style={{ background: appColor(hash(slug)) }} aria-hidden>
      {name.trim().slice(0, 1).toLocaleUpperCase('tr') || '?'}
    </span>
  )
}
