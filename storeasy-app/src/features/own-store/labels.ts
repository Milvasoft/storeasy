import type { BadgeTone } from '@/components/ui/Badge'
import type { OwnStoreText } from './i18n'
import { STOREFRONT_LIMITS, StorefrontVisibility } from './types'

export const VISIBILITIES = [StorefrontVisibility.Public, StorefrontVisibility.Link, StorefrontVisibility.Members] as const

export function visibilityText(visibility: StorefrontVisibility, t: OwnStoreText): { label: string; description: string } {
  switch (visibility) {
    case StorefrontVisibility.Public:
      return t.visibility.public
    case StorefrontVisibility.Link:
      return t.visibility.link
    default:
      return t.visibility.members
  }
}

export function visibilityTone(visibility: StorefrontVisibility): BadgeTone {
  return visibility === StorefrontVisibility.Public ? 'success' : visibility === StorefrontVisibility.Link ? 'info' : 'neutral'
}

/** The API's address rule (StorefrontRules.IsSlug): small letters, digits and single hyphens between them. */
export function isSlug(value: string): boolean {
  return value.length >= STOREFRONT_LIMITS.slugMin && value.length <= STOREFRONT_LIMITS.slugMax && /^[a-z0-9]+(-[a-z0-9]+)*$/.test(value)
}

const FOLD: Record<string, string> = { ı: 'i', ş: 's', ğ: 'g', ü: 'u', ö: 'o', ç: 'c' }

/** An address proposed from a store name; "" when nothing usable is left. */
export function slugOf(name: string): string {
  const slug = name
    .toLocaleLowerCase('tr')
    .replace(/[ışğüöç]/g, (letter) => FOLD[letter])
    .normalize('NFD')
    .replace(/[^a-z0-9]+/g, '-')
    .slice(0, STOREFRONT_LIMITS.slugMax)
    .replace(/^-+|-+$/g, '')
  return isSlug(slug) ? slug : ''
}

const ANDROID_VERSIONS: Record<number, string> = {
  21: '5.0',
  22: '5.1',
  23: '6.0',
  24: '7.0',
  25: '7.1',
  26: '8.0',
  27: '8.1',
  28: '9',
  29: '10',
  30: '11',
  31: '12',
  32: '12L',
  33: '13',
  34: '14',
  35: '15',
  36: '16',
}

/** The Android version of an API level; null when the level is not in the table. */
export function androidVersion(minSdk: number | null | undefined): string | null {
  if (minSdk == null) {
    return null
  }
  return minSdk < 21 ? '5.0' : (ANDROID_VERSIONS[minSdk] ?? null)
}

/** "2.4.1", or the version code of a package without a version name. */
export function versionText(version: { VersionName?: string | null; VersionCode?: number | string | null }): string {
  return version.VersionName || String(version.VersionCode ?? '')
}

export type Device = 'android' | 'apple' | 'other'

/** What the page is opened on; only an Android device can install the package. */
export function deviceOf(userAgent: string): Device {
  if (/android/i.test(userAgent)) {
    return 'android'
  }
  return /iphone|ipad|ipod/i.test(userAgent) ? 'apple' : 'other'
}

/** An address without its protocol, for reading. */
export function shortUrl(url: string): string {
  return url.replace(/^https?:\/\//, '').replace(/\?.*$/, '')
}

/** Starts a file download without leaving the page (the storage answers it as an attachment). */
export function startDownload(url: string): void {
  const link = document.createElement('a')
  link.href = url
  link.rel = 'noopener'
  link.style.display = 'none'
  document.body.appendChild(link)
  link.click()
  link.remove()
}
