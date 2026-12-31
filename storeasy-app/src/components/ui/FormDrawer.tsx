import { useId, type FormEvent, type ReactNode } from 'react'
import { useI18n } from '@/lib/i18n/I18nContext'
import { Callout } from './Feedback'
import { Modal } from './Modal'
import { Button } from './primitives'

/**
 * A form in a right side drawer: the fields, the refusal of the server below them, and "Cancel" and the save button in the
 * footer. A submit that leaves errors puts the focus on the first field with one.
 */
export function FormDrawer({
  title,
  description,
  tour,
  saving,
  saveLabel,
  error,
  onSubmit,
  onClose,
  children,
}: {
  title: string
  description?: string
  tour: string
  saving: boolean
  saveLabel: string
  error: string | null
  onSubmit: () => void
  onClose: () => void
  children: ReactNode
}) {
  const { t: base } = useI18n()
  const formId = useId()
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = event.currentTarget
    onSubmit()
    // Once the errors are drawn, the first field with one gets the focus.
    requestAnimationFrame(() => form.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus())
  }
  return (
    <Modal
      open
      variant="drawer"
      onClose={onClose}
      title={title}
      description={description}
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            {base.common.cancel}
          </Button>
          <Button type="submit" form={formId} variant="primary" loading={saving} data-tour={`${tour}-save`}>
            {saveLabel}
          </Button>
        </>
      }
    >
      <form id={formId} className="grid gap-4" noValidate data-tour-scope={tour} onSubmit={submit}>
        {children}
        {error ? (
          <div role="alert">
            <Callout tone="danger">{error}</Callout>
          </div>
        ) : null}
      </form>
    </Modal>
  )
}
