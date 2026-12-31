import { useEffect, useId, useRef } from 'react'
import { createPortal } from 'react-dom'
import { Activity, ArrowRight, Layers, ShieldCheck, type LucideIcon } from 'lucide-react'
import { LogoMark } from '@/components/layout/Logo'
import { Button } from '@/components/ui/primitives'
import { interpolate } from '@/lib/i18n/interpolate'
import { useTourText } from './i18n'

const GAIN_ICONS: LucideIcon[] = [Layers, ShieldCheck, Activity]

/**
 * The first visit invitation: one question over the page. It never starts the tour by itself; either answer is
 * final (the invitation does not come back), and "not now" says where the tour waits.
 */
export function TourInvitation({ stepCount, onStart, onLater }: { stepCount: number; onStart: () => void; onLater: () => void }) {
  const t = useTourText()
  const titleId = useId()
  const bodyId = useId()
  const startRef = useRef<HTMLButtonElement>(null)
  const panelRef = useRef<HTMLDivElement>(null)
  const later = useRef(onLater)
  later.current = onLater

  useEffect(() => {
    const previousOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    startRef.current?.focus()
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault()
        later.current()
        return
      }
      if (event.key !== 'Tab' || !panelRef.current) {
        return
      }
      const buttons = Array.from(panelRef.current.querySelectorAll<HTMLElement>('button'))
      const first = buttons[0]
      const last = buttons[buttons.length - 1]
      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault()
        last.focus()
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault()
        first.focus()
      }
    }
    window.addEventListener('keydown', onKeyDown, true)
    return () => {
      window.removeEventListener('keydown', onKeyDown, true)
      document.body.style.overflow = previousOverflow
    }
  }, [])

  return createPortal(
    <div
      ref={panelRef}
      className="tour-invite animate-fade-in"
      role="dialog"
      aria-modal="true"
      aria-labelledby={titleId}
      aria-describedby={bodyId}
    >
      <div className="tour-invite-in animate-scale-in">
        <div className="flex items-start gap-3">
          <LogoMark size={32} />
          <div className="grid gap-1">
            <h2 id={titleId} className="pg-t">
              {t.invite.title}
            </h2>
            <p id={bodyId} className="m-0 text-fg2">
              {t.invite.body}
            </p>
          </div>
        </div>
        <ul className="m-0 grid list-none gap-2.5 rounded-md bg-well p-3.5">
          {t.invite.gains.map((gain, index) => {
            const Icon = GAIN_ICONS[index] ?? Layers
            return (
              <li key={gain} className="flex items-center gap-2.5 text-[13.5px]">
                <Icon className="h-4 w-4 flex-none text-accent-text" aria-hidden />
                {gain}
              </li>
            )
          })}
        </ul>
        <p className="m-0 text-[13px] text-fg3">
          {interpolate(t.invite.meta, { count: stepCount })}. {t.invite.laterHint}
        </p>
        <div className="flex flex-wrap items-center gap-2">
          <Button ref={startRef} variant="primary" onClick={onStart}>
            {t.invite.start}
            <ArrowRight aria-hidden />
          </Button>
          <Button variant="ghost" onClick={onLater}>
            {t.invite.later}
          </Button>
        </div>
      </div>
    </div>,
    document.body,
  )
}
