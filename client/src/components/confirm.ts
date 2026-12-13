import type { MouseEvent } from 'react'

// For buttons that can't be undone: asks "Are you sure?" first. Cancel stops the form from being sent.
export function confirmFirst(question: string) {
  return (event: MouseEvent) => {
    if (!window.confirm(question)) event.preventDefault()
  }
}
