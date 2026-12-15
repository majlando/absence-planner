// My requests: the employee's own holiday requests, with Withdraw and Cancel buttons.
// New requests are made on the home page, under the calendar.
import { Form, Link, useActionData, useLoaderData, useNavigation, type ActionFunctionArgs } from 'react-router'
import { api, errorMessages, loaderError } from '../api/index.ts'
import type { RequestResponse } from '../api/ApiClient.ts'
import { accountLabel } from '../components/BalanceTable.tsx'
import { ConfirmButton } from '../components/ConfirmButton.tsx'
import { StatusLabel } from '../components/StatusLabel.tsx'
import { formatDate, today } from '../components/calendar.ts'
import { PageTitle } from '../components/PageTitle.tsx'

export async function myRequestsLoader() {
  try {
    const response = await api.api.getApiRequestsMine()
    return response.data
  } catch (failed) {
    return loaderError(failed)
  }
}

// Each row can have a "Withdraw" button (pending) or a "Cancel" button (approved, not started yet).
export async function myRequestsAction({ request }: ActionFunctionArgs) {
  const form = await request.formData()
  const id = String(form.get('id'))
  try {
    if (form.get('intent') === 'withdraw') {
      await api.api.postApiRequestsWithdraw(id)
      return { errors: [], message: 'Request withdrawn' }
    }
    await api.api.postApiRequestsCancel(id)
    // The same words as the request's new status label
    return { errors: [], message: 'Cancel requested. Accounting decides.' }
  } catch (failed) {
    return { errors: await errorMessages(failed) }
  }
}

export function MyRequestsPage() {
  const requests = useLoaderData() as RequestResponse[]
  const result = useActionData() as { errors: string[]; message?: string } | undefined
  // True while submitting: the buttons are disabled, so a double-click doesn't submit twice.
  const busy = useNavigation().state === 'submitting'

  return (
    <>
      <PageTitle text="My requests" />
      <h1>My requests</h1>
      {result?.message && <p role="status">{result.message}</p>}
      {result?.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}
      <p>
        To request holiday, click a day in the calendar on <Link to="/">Home</Link>.
      </p>

      {requests.length === 0 ? (
        <p>No requests yet</p>
      ) : (
        <div className="scroll">
          <table>
            <thead>
              <tr>
                <th>Start date</th>
                <th>End date</th>
                <th>Status</th>
                <th className="num">Hours</th>
                <th>Account</th>
                <th>Comment</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {requests.map((r) => (
                <tr key={r.id}>
                  <td>{formatDate(r.startDate)}</td>
                  <td>{formatDate(r.endDate)}</td>
                  <td>
                    <StatusLabel status={r.status} />
                  </td>
                  <td className="num">{r.hours.toFixed(2)}</td>
                  <td>{accountLabel(r.account)}</td>
                  <td className="wrap">{r.comment}</td>
                  <td>
                    {r.status === 'Pending' && (
                      <Form method="post">
                        <input type="hidden" name="id" value={r.id} />
                        <ConfirmButton
                          question="Withdraw this request?"
                          name="intent"
                          value="withdraw"
                          disabled={busy}
                          className="secondary"
                        >
                          Withdraw
                        </ConfirmButton>
                      </Form>
                    )}
                    {/* Approved holiday that hasn't started: ask accounting to cancel it. */}
                    {r.status === 'Approved' && r.startDate > today() && (
                      <Form method="post">
                        <input type="hidden" name="id" value={r.id} />
                        <ConfirmButton
                          question="Ask accounting to cancel this holiday?"
                          confirmLabel="Ask to cancel"
                          name="intent"
                          value="cancel"
                          disabled={busy}
                          className="secondary"
                        >
                          Cancel
                        </ConfirmButton>
                      </Form>
                    )}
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
