import { Info } from 'lucide-react'
import { Tooltip } from './Menu'

/** The "i" before a label: what the field or figure means, on hover, focus or tap. Screen readers get the text as its name. */
export function InfoTip({ text }: { text: string }) {
  return (
    <Tooltip content={text}>
      <button
        type="button"
        data-info-tip
        aria-label={text}
        className="relative inline-grid h-4 w-4 shrink-0 cursor-help place-items-center rounded-full text-fg3 after:absolute after:-inset-2 hover:text-fg"
      >
        <Info className="h-3.5 w-3.5" aria-hidden />
      </button>
    </Tooltip>
  )
}
