// Pending requests: what accounting must decide on. Holiday requests and transfer requests in separate tables.
import { Form, Link, useActionData, useLoaderData, useNavigation, type ActionFunctionArgs } from 'react-router'
import { api, errorMessages, loaderError } from '../api/index.ts'
import type { RequestResponse, TransferResponse } from '../api/ApiClient.ts'
import { accountLabel, holidayYearLabel } from '../components/BalanceTable.tsx'
import { ConfirmButton } from '../components/ConfirmButton.tsx'
import { formatDate } from '../components/calendar.ts'
import { PageTitle } from '../components/PageTitle.tsx'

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

// The words on the two buttons in a row, and in the message afterwards.
// For a request to cancel holiday, "Approve" would be unclear, so the buttons say what happens to the holiday.
const words = {
  request: { approve: 'Approve', reject: 'Reject', approved: 'Approved', rejected: 'Rejected' },
  cancel: { approve: 'Cancel holiday', reject: 'Keep holiday', approved: 'Holiday cancelled', rejected: 'Holiday kept' },
  transfer: { approve: 'Approve', reject: 'Reject', approved: 'Approved', rejected: 'Rejected' },
}

type Kind = keyof typeof words

// Each row has an approve and a reject button. The "intent" button value says which one was clicked,
// and the hidden "kind" field says whether the row is a holiday request, a request to cancel holiday, or a transfer.
export async function pendingRequestsAction({ request }: ActionFunctionArgs) {
  const form = await request.formData()
  const id = String(form.get('id'))
  const decision = { comment: String(form.get('comment')) || null } // empty field = no comment
  const approve = form.get('intent') === 'approve'
  const kind = String(form.get('kind')) as Kind
  try {
    if (kind === 'transfer') {
      if (approve) await api.api.postApiTransfersApprove(id, decision)
      else await api.api.postApiTransfersReject(id, decision)
    } else {
      // A request to cancel holiday is approved or rejected like any other request.
      if (approve) await api.api.postApiRequestsApprove(id, decision)
      else await api.api.postApiRequestsReject(id, decision)
    }
  } catch (failed) {
    return { errors: await errorMessages(failed) }
  }
  // e.g. "Approved: Anne Jensen, 15-02-2027 – 19-02-2027". The row itself is gone now.
  return { errors: [], message: `${approve ? words[kind].approved : words[kind].rejected}: ${form.get('what')}` }
}

// The comment field and the two buttons in each row. "what" is shown in the message afterwards.
function Decision({ id, kind, what }: { id: string; kind: Kind; what: string }) {
  // True while submitting: the buttons are disabled, so a double-click doesn't submit twice.
  const busy = useNavigation().state === 'submitting'

  return (
    <Form method="post" className="decision">
      <input type="hidden" name="id" value={id} />
      <input type="hidden" name="kind" value={kind} />
      <input type="hidden" name="what" value={what} />
      {/* Enter in a field clicks the form's first submit button (Approve), so typing a reason
          to reject and pressing Enter would approve. Here Enter does nothing. */}
      <input
        name="comment"
        aria-label="Comment"
        placeholder="Comment"
        maxLength={500}
        onKeyDown={(event) => event.key === 'Enter' && event.preventDefault()}
      />
      <button type="submit" name="intent" value="approve" disabled={busy}>
        {words[kind].approve}
      </button>{' '}
      <ConfirmButton question={`${words[kind].reject}: ${what}?`} name="intent" value="reject" disabled={busy} className="secondary">
        {words[kind].reject}
      </ConfirmButton>
    </Form>
  )
}

export function PendingRequestsPage() {
  const { requests, transfers } = useLoaderData() as PendingData
  const result = useActionData() as { errors: string[]; message?: string } | undefined

  return (
    <>
      <PageTitle text="Pending requests" />
      <h1>Pending requests</h1>
      {result?.message && <p role="status">{result.message}</p>}
      {result?.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}

      <h2>Holiday requests</h2>
      {requests.length === 0 ? (
        <p>No pending requests</p>
      ) : (
        <div className="scroll">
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
                  <td>
                    {/* Links to the employee page, e.g. to check the balance before deciding */}
                    <Link to={`/employees/${r.userId}`}>{r.name}</Link>
                  </td>
                  <td>{r.status === 'CancelRequested' ? 'Cancel holiday' : 'Holiday'}</td>
                  <td>{accountLabel(r.account)}</td>
                  <td>{formatDate(r.startDate)}</td>
                  <td>{formatDate(r.endDate)}</td>
                  <td className="num">{r.hours.toFixed(2)}</td>
                  <td>
                    <Decision
                      id={r.id}
                      kind={r.status === 'CancelRequested' ? 'cancel' : 'request'}
                      what={`${r.name}, ${formatDate(r.startDate)} – ${formatDate(r.endDate)}`}
                    />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* Requests to move holiday to the next holiday year */}
      <h2>Transfer requests</h2>
      {transfers.length === 0 ? (
        <p>No pending transfers</p>
      ) : (
        <div className="scroll">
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
                  <td>
                    <Link to={`/employees/${t.userId}`}>{t.name}</Link>
                  </td>
                  <td>{holidayYearLabel('Weeks1To5', t.periodStart)}</td>
                  <td className="num">{t.hours.toFixed(2)}</td>
                  <td>
                    <Decision id={t.id} kind="transfer" what={`${t.name}, transfer of ${t.hours.toFixed(2)} hours`} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
