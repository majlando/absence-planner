import { useId, useRef, type ComponentProps } from 'react'

type Props = ComponentProps<'button'> & {
  // The question in the box, e.g. "Withdraw this request?"
  question: string
  // The text on the button in the box. Default: the same as the button itself.
  confirmLabel?: string
}

// For buttons that can't be undone (Withdraw, Cancel, Reject, Remove): asks "Are you sure?" in a box first.
// It uses the browser's own <dialog>, so Escape closes it and the keyboard focus moves into it by itself.
// The button in the box sends the form with the same name and value as a normal submit button would.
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
