import { Form, useActionData, useLoaderData, useNavigation, useSearchParams, type ActionFunctionArgs } from 'react-router'
import { api, errorMessages, loaderError } from '../api/index.ts'
import type { BalanceResponse, RequestCheckResponse, RequestResponse } from '../api/ApiClient.ts'
import { accountLabel, accounts, BalanceTable, usableNow } from '../components/BalanceTable.tsx'
import { ConfirmButton } from '../components/ConfirmButton.tsx'
import { StatusLabel } from '../components/StatusLabel.tsx'
import { formatDate, today } from '../components/calendar.ts'
import { PageTitle } from '../components/PageTitle.tsx'

type MyRequestsData = { requests: RequestResponse[]; balances: BalanceResponse[] }

// The logged-in user's own holiday requests, and their balances for the hours left in each account.
export async function myRequestsLoader() {
  try {
    const me = await api.api.getApiAuthMe()
    const requests = await api.api.getApiRequestsMine()
    const balances = await api.api.getApiBalances(me.data.id).catch((failed) => {
      // No employment details registered yet (404): no balances.
      if (failed instanceof Response && failed.status === 404) return { data: [] }
      throw failed
    })
    return { requests: requests.data, balances: balances.data }
  } catch (failed) {
    return loaderError(failed)
  }
}

// What the action returns. check is there after "Check cost", sent after "Send request".
type ActionResult = { errors: string[]; account?: string; check?: RequestCheckResponse; sent?: boolean }

// The page has four buttons: "Check cost" and "Send request" in the request form, and "Withdraw" or "Cancel" per row.
export async function myRequestsAction({ request }: ActionFunctionArgs): Promise<ActionResult> {
  const form = await request.formData()
  const intent = form.get('intent')
  const newRequest = {
    account: String(form.get('account')),
    startDate: String(form.get('startDate')),
    endDate: String(form.get('endDate')),
  }
  try {
    if (intent === 'withdraw') {
      await api.api.postApiRequestsWithdraw(String(form.get('id')))
      return { errors: [] }
    }
    if (intent === 'cancel') {
      await api.api.postApiRequestsCancel(String(form.get('id')))
      return { errors: [] }
    }
    if (intent === 'send') {
      await api.api.postApiRequests(newRequest)
      return { errors: [], sent: true }
    }
    // "Check cost": nothing is saved.
    const response = await api.api.postApiRequestsCheck(newRequest)
    return { errors: [], account: newRequest.account, check: response.data }
  } catch (failed) {
    // 404 means no employment details are registered yet.
    if (failed instanceof Response && failed.status === 404) return { errors: ['No employment registered'] }
    return { errors: await errorMessages(failed) }
  }
}

export function MyRequestsPage() {
  const { requests, balances } = useLoaderData() as MyRequestsData
  const result = useActionData() as ActionResult | undefined
  const check = result?.check
  // True while a form is being sent, so a double-click can't send it twice.
  const busy = useNavigation().state === 'submitting'
  // A day clicked in My calendar on the home page (?date=yyyy-mm-dd) fills in both dates, until the request is sent.
  const clicked = useSearchParams()[0].get('date') ?? undefined
  const date = result?.sent ? undefined : clicked

  return (
    <>
      <PageTitle text="My requests" />
      <h1>My requests</h1>
      {result?.sent && <p role="status">Request sent</p>}
      {result?.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}

      <h2>Request holiday</h2>
      {/* A new key empties the form after a request is sent. */}
      <Form method="post" aria-label="Request holiday" key={requests.length}>
        <div className="row">
          <label>
            Start date <input name="startDate" type="date" required defaultValue={date} />
          </label>
          <label>
            End date <input name="endDate" type="date" required defaultValue={date} />
          </label>
          <label>
            Account{' '}
            <select name="account">
              {accounts.map((a) => (
                <option key={a.key} value={a.key}>
                  {a.label} ({usableNow(balances, a.key, today()).toFixed(2)} hours left)
                </option>
              ))}
            </select>
          </label>
        </div>
        <button type="submit" name="intent" value="check" disabled={busy} className="secondary">
          Check cost
        </button>{' '}
        <button type="submit" name="intent" value="send" disabled={busy}>
          Send request
        </button>
      </Form>

      {/* The answer to "Check cost", right under the form. Nothing is saved yet. */}
      {check && (
        <>
          <p>Cost: {check.hours.toFixed(2)} hours</p>
          {check.errors.map((error) => (
            <p role="alert" key={error}>
              {error}
            </p>
          ))}
          {check.warnings.map((warning) => (
            <p key={warning}>
              <strong>Warning:</strong> {warning}
            </p>
          ))}
          <h3>Balance afterwards</h3>
          <BalanceTable balances={check.balancesAfter.filter((b) => b.account === result?.account)} />
        </>
      )}

      <h2>Requests</h2>
      {requests.length === 0 ? (
        <p>No requests yet</p>
      ) : (
        <div className="scroll">
          <table>
            <thead>
              <tr>
                <th>Account</th>
                <th>Start date</th>
                <th>End date</th>
                <th className="num">Hours</th>
                <th>Status</th>
                <th>Comment</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {requests.map((r) => (
                <tr key={r.id}>
                  <td>{accountLabel(r.account)}</td>
                  <td>{formatDate(r.startDate)}</td>
                  <td>{formatDate(r.endDate)}</td>
                  <td className="num">{r.hours.toFixed(2)}</td>
                  <td>
                    <StatusLabel status={r.status} />
                  </td>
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
