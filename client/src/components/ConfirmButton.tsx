import { useId, useRef, type ComponentProps } from 'react'

type Props = ComponentProps<'button'> & {
  // The question in the dialog, e.g. "Withdraw this request?"
  question: string
  // The confirm button's text. Default: the same as the button itself.
  confirmLabel?: string
}

// A button for actions that can't be undone (Withdraw, Cancel, Reject, Remove): asks "Are you sure?" first.
// The browser's own <dialog> takes care of Escape and keyboard focus.
// The confirm button submits the form with the same name and value as a normal submit button.
export function ConfirmButton({ question, confirmLabel, name, value, children, ...button }: Props) {
  const dialog = useRef<HTMLDialogElement>(null)
  const questionId = useId()

  return (
    <>
      <button type="button" {...button} onClick={() => dialog.current?.showModal()}>
        {children}
      </button>
      <dialog ref={dialog} aria-labelledby={questionId}>
        <p id={questionId}>{question}</p>
        <div className="dialog-buttons">
          <button type="button" className="secondary" onClick={() => dialog.current?.close()}>
            Go back
          </button>
          <button type="submit" name={name} value={value} onClick={() => dialog.current?.close()}>
            {confirmLabel ?? children}
          </button>
        </div>
      </dialog>
    </>
  )
}
