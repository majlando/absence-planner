import { Form, redirect, useActionData, useLoaderData, type ActionFunctionArgs } from 'react-router'
import { api, errorMessages } from '../api/index.ts'
import type { RequestResponse } from '../api/ApiClient.ts'
import { accountLabel } from '../components/BalanceTable.tsx'

// Only accounting and admins may see this page. Others are sent to the home page.
export async function pendingRequestsLoader() {
  try {
    const response = await api.api.getApiRequestsPending()
    return response.data
  } catch {
    return redirect('/')
  }
}

// Each row has an "Approve" and a "Reject" button. The "intent" button value says which one was clicked.
export async function pendingRequestsAction({ request }: ActionFunctionArgs) {
  const form = await request.formData()
  const id = String(form.get('id'))
  const decision = { comment: String(form.get('comment')) || null } // empty field = no comment
  try {
    if (form.get('intent') === 'approve') {
      await api.api.postApiRequestsApprove(id, decision)
    } else {
      await api.api.postApiRequestsReject(id, decision)
    }
  } catch (failed) {
    return { errors: await errorMessages(failed) }
  }
  return { errors: [] }
}

export function PendingRequestsPage() {
  const requests = useLoaderData() as RequestResponse[]
  const result = useActionData() as { errors: string[] } | undefined

  return (
    <>
      <h1>Pending requests</h1>
      {result?.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}

      {requests.length === 0 ? (
        <p>No pending requests</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Name</th>
              <th>Account</th>
              <th>Start date</th>
              <th>End date</th>
              <th>Hours</th>
              <th>Decision</th>
            </tr>
          </thead>
          <tbody>
            {requests.map((r) => (
              <tr key={r.id}>
                <td>{r.name}</td>
                <td>{accountLabel(r.account)}</td>
                <td>{r.startDate}</td>
                <td>{r.endDate}</td>
                <td>{r.hours.toFixed(2)}</td>
                <td>
                  <Form method="post">
                    <input type="hidden" name="id" value={r.id} />
                    <input name="comment" aria-label="Comment" placeholder="Comment" maxLength={500} />
                    <button type="submit" name="intent" value="approve">
                      Approve
                    </button>{' '}
                    <button type="submit" name="intent" value="reject">
                      Reject
                    </button>
                  </Form>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  )
}
