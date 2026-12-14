import { Form, useActionData, useLoaderData, useNavigation, type ActionFunctionArgs } from 'react-router'
import { api, errorMessages, loaderError } from '../api/index.ts'
import type { RequestResponse, TransferResponse } from '../api/ApiClient.ts'
import { accountLabel, holidayYearLabel } from '../components/BalanceTable.tsx'
import { ConfirmButton } from '../components/ConfirmButton.tsx'
import { formatDate } from '../components/calendar.ts'

type PendingData = { requests: RequestResponse[]; transfers: TransferResponse[] }

// Only accounting and admins may see this page. Others are sent to the home page.
export async function pendingRequestsLoader() {
  try {
    const requests = await api.api.getApiRequestsPending()
    const transfers = await api.api.getApiTransfersPending()
    return { requests: requests.data, transfers: transfers.data }
  } catch (failed) {
    return loaderError(failed)
  }
}

// Each row has an "Approve" and a "Reject" button. The "intent" button value says which one was clicked,
// and the hidden "kind" field says if the row is a holiday request or a transfer.
export async function pendingRequestsAction({ request }: ActionFunctionArgs) {
  const form = await request.formData()
  const id = String(form.get('id'))
  const decision = { comment: String(form.get('comment')) || null } // empty field = no comment
  const approve = form.get('intent') === 'approve'
  try {
    if (form.get('kind') === 'transfer') {
      if (approve) await api.api.postApiTransfersApprove(id, decision)
      else await api.api.postApiTransfersReject(id, decision)
    } else {
      if (approve) await api.api.postApiRequestsApprove(id, decision)
      else await api.api.postApiRequestsReject(id, decision)
    }
  } catch (failed) {
    return { errors: await errorMessages(failed) }
  }
  // e.g. "Approved: Anne Jensen, 15-02-2027 – 19-02-2027". The row itself is gone now.
  return { errors: [], message: `${approve ? 'Approved' : 'Rejected'}: ${form.get('what')}` }
}

// The comment field and the two buttons in each row. "what" is shown in the message afterwards.
function Decision({ id, kind, what }: { id: string; kind: 'request' | 'transfer'; what: string }) {
  // True while a form is being sent, so a double-click can't send it twice.
  const busy = useNavigation().state === 'submitting'

  return (
    <Form method="post">
      <input type="hidden" name="id" value={id} />
      <input type="hidden" name="kind" value={kind} />
      <input type="hidden" name="what" value={what} />
      <input name="comment" aria-label="Comment" placeholder="Comment" maxLength={500} />
      <button type="submit" name="intent" value="approve" disabled={busy}>
        Approve
      </button>{' '}
      <ConfirmButton question={`Reject: ${what}?`} name="intent" value="reject" disabled={busy} className="secondary">
        Reject
      </ConfirmButton>
    </Form>
  )
}

export function PendingRequestsPage() {
  const { requests, transfers } = useLoaderData() as PendingData
  const result = useActionData() as { errors: string[]; message?: string } | undefined

  return (
    <>
      <h1>Pending requests</h1>
      {result?.message && <p role="status">{result.message}</p>}
      {result?.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}

      <h2>Holiday</h2>
      {requests.length === 0 ? (
        <p>No pending requests</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Name</th>
              <th>Asks for</th>
              <th>Account</th>
              <th>Start date</th>
              <th>End date</th>
              <th className="num">Hours</th>
              <th>Decision</th>
            </tr>
          </thead>
          <tbody>
            {requests.map((r) => (
              <tr key={r.id}>
                <td>{r.name}</td>
                <td>{r.status === 'CancelRequested' ? 'Cancel holiday' : 'Holiday'}</td>
                <td>{accountLabel(r.account)}</td>
                <td>{formatDate(r.startDate)}</td>
                <td>{formatDate(r.endDate)}</td>
                <td className="num">{r.hours.toFixed(2)}</td>
                <td>
                  <Decision id={r.id} kind="request" what={`${r.name}, ${formatDate(r.startDate)} – ${formatDate(r.endDate)}`} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      <h2>Transfers to the next holiday year</h2>
      {transfers.length === 0 ? (
        <p>No pending transfers</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Name</th>
              <th>From holiday year</th>
              <th className="num">Hours</th>
              <th>Decision</th>
            </tr>
          </thead>
          <tbody>
            {transfers.map((t) => (
              <tr key={t.id}>
                <td>{t.name}</td>
                <td>{holidayYearLabel('Weeks1To5', t.periodStart)}</td>
                <td className="num">{t.hours.toFixed(2)}</td>
                <td>
                  <Decision id={t.id} kind="transfer" what={`${t.name}, transfer of ${t.hours.toFixed(2)} hours`} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  )
}
