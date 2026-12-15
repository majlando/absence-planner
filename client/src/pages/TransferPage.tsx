// Transfer holiday: move up to 1 week of weeks 1–5 holiday to the next holiday year.
import { Form, useActionData, useLoaderData, useNavigation, type ActionFunctionArgs } from 'react-router'
import { api, errorMessages, loaderError } from '../api/index.ts'
import type { BalanceResponse, TransferResponse } from '../api/ApiClient.ts'
import { holidayYearLabel } from '../components/BalanceTable.tsx'
import { StatusLabel } from '../components/StatusLabel.tsx'
import { PageTitle } from '../components/PageTitle.tsx'

type TransferData = { years: BalanceResponse[]; transfers: TransferResponse[] }

// The weeks 1–5 holiday years with hours left, and the user's own transfers.
export async function transferLoader() {
  try {
    const me = await api.api.getApiAuthMe()
    const balances = await api.api.getApiBalances(me.data.id)
    const transfers = await api.api.getApiTransfersMine()
    const years = balances.data.filter((b) => b.account === 'Weeks1To5' && b.remaining > 0)
    return { years, transfers: transfers.data }
  } catch (failed) {
    // 404 means no employment details are registered yet.
    if (failed instanceof Response && failed.status === 404) return { years: [], transfers: [] }
    return loaderError(failed)
  }
}

export async function transferAction({ request }: ActionFunctionArgs) {
  const form = await request.formData()
  try {
    await api.api.postApiTransfers({ periodStart: String(form.get('periodStart')), hours: Number(form.get('hours')) })
  } catch (failed) {
    return { errors: await errorMessages(failed) }
  }
  return { errors: [], sent: true }
}

export function TransferPage() {
  const { years, transfers } = useLoaderData() as TransferData
  const result = useActionData() as { errors: string[]; sent?: boolean } | undefined
  // True while submitting: the button is disabled, so a double-click doesn't submit twice.
  const busy = useNavigation().state === 'submitting'

  return (
    <>
      <PageTitle text="Transfer holiday" />
      <h1>Transfer holiday</h1>
      <p>
        You can ask to move up to 1 week of weeks 1–5 holiday to the next holiday year. Accounting approves or
        rejects it.
      </p>
      {result?.sent && <p role="status">Transfer requested</p>}
      {result?.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}

      {years.length === 0 ? (
        <p>No weeks 1–5 holiday left to transfer</p>
      ) : (
        <Form method="post" aria-label="Transfer holiday" key={transfers.length}>
          <div className="row">
            <label>
              From holiday year{' '}
              <select name="periodStart">
                {years.map((y) => (
                  <option key={y.periodStart} value={y.periodStart}>
                    {holidayYearLabel(y.account, y.periodStart)} ({y.remaining.toFixed(2)} hours left)
                  </option>
                ))}
              </select>
            </label>
            <label>
              Hours <input name="hours" type="number" step="0.01" min="0.01" required />
            </label>
          </div>
          <button type="submit" disabled={busy}>
            Request transfer
          </button>
        </Form>
      )}

      <h2>My transfers</h2>
      {transfers.length === 0 ? (
        <p>No transfers yet</p>
      ) : (
        <div className="scroll">
          <table>
            <thead>
              <tr>
                <th>From holiday year</th>
                <th className="num">Hours</th>
                <th>Status</th>
                <th>Comment</th>
              </tr>
            </thead>
            <tbody>
              {transfers.map((t) => (
                <tr key={t.id}>
                  <td>{holidayYearLabel('Weeks1To5', t.periodStart)}</td>
                  <td className="num">{t.hours.toFixed(2)}</td>
                  <td>
                    <StatusLabel status={t.status} />
                  </td>
                  <td className="wrap">{t.comment}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
