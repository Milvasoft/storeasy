import { useSyncExternalStore } from 'react'

// Below Tailwind's lg: the menu is a drawer behind the slim bar.
const QUERY = '(max-width: 1023.98px)'

function media(): MediaQueryList | null {
  return typeof window !== 'undefined' && typeof window.matchMedia === 'function' ? window.matchMedia(QUERY) : null
}

function subscribe(listener: () => void): () => void {
  const list = media()
  list?.addEventListener('change', listener)
  return () => list?.removeEventListener('change', listener)
}

function snapshot(): boolean {
  return media()?.matches ?? false
}

/** True where the shell has its slim bar instead of the standing menu, so parts that poll exist only once. */
export function useIsCompact(): boolean {
  return useSyncExternalStore(subscribe, snapshot, () => false)
}
