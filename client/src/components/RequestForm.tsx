import { Form, useNavigation } from 'react-router'
import type { BalanceResponse, RequestCheckResponse } from '../api/ApiClient.ts'
import { accounts, BalanceTable, usableNow } from './BalanceTable.tsx'
import { today } from './calendar.ts'

// What the home page's action returns. check is there after "Check cost", sent after "Send request".
export type RequestResult = { errors: string[]; account?: string; check?: RequestCheckResponse; sent?: boolean }

type Props = { balances: BalanceResponse[]; date: string | undefined; requestCount: number; result: RequestResult | undefined }

// The form to request holiday, on the home page under the calendar.
// date is the day clicked in the calendar: it fills in both dates.
export function RequestForm({ balances, date, requestCount, result }: Props) {
  // True while the form is being sent, so a double-click can't send it twice.
  const busy = useNavigation().state === 'submitting'
  const check = result?.check

  return (
    <>
      <h2>Request holiday</h2>
      {result?.sent && <p role="status">Request sent. You can follow it in My requests.</p>}
      {result?.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}

      {/* A new key starts the form again: after a request is sent (one more request), or when another day is clicked. */}
      <Form method="post" aria-label="Request holiday" key={`${requestCount}-${date}`}>
        <div className="row">
          <label>
            Start date <input name="startDate" type="date" required defaultValue={date} />
          </label>
          <label>
            {/* After a click in the calendar, the cursor goes here: most holidays are longer than one day. */}
            End date <input name="endDate" type="date" required defaultValue={date} autoFocus={date !== undefined} />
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
    </>
  )
}
