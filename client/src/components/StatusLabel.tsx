// A request's status as a small coloured label, in the same colours as the calendar boxes.
const labels: Record<string, { text: string; className: string }> = {
  Pending: { text: 'Pending', className: 'pending' },
  Approved: { text: 'Approved', className: 'approved' },
  CancelRequested: { text: 'Cancel requested', className: 'pending' },
}

export function StatusLabel({ status }: { status: string }) {
  // Rejected, Withdrawn and Cancelled are grey: they are no longer holiday.
  const label = labels[status] ?? { text: status, className: 'closed' }
  return <span className={`status ${label.className}`}>{label.text}</span>
}
