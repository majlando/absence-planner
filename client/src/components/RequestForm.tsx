import { useEffect, useState } from 'react'
import { Form, useNavigation } from 'react-router'
import { api, errorMessages } from '../api/index.ts'
import type { BalanceResponse, RequestCheckResponse } from '../api/ApiClient.ts'
import { accounts, BalanceTable, usableNow } from './BalanceTable.tsx'
import { today } from './calendar.ts'

// What the home page's action returns after "Send request".
export type RequestResult = { errors: string[]; sent?: boolean }

// The answer to "what would this request cost?": the check from the API, or the errors if the check failed.
type Check = { check?: RequestCheckResponse; errors: string[] }

type Props = { balances: BalanceResponse[]; date: string | undefined; result: RequestResult | undefined }

// The form to request holiday, on the home page under the calendar.
// date is the day clicked in the calendar: it fills in both dates.
export function RequestForm({ balances, date, result }: Props) {
  // True while the form is being sent, so a double-click can't send it twice.
  const busy = useNavigation().state === 'submitting'
  // The fields are kept here too, so the cost can be checked each time one changes.
  const [startDate, setStartDate] = useState(date ?? '')
  const [endDate, setEndDate] = useState(date ?? '')
  const [account, setAccount] = useState(accounts[0].key)
  const [cost, setCost] = useState<Check>()

  // Shows the cost as soon as both dates are filled in. Nothing is saved.
  useEffect(() => {
    if (!startDate || !endDate) {
      setCost(undefined)
      return
    }
    // Waits a moment, so typing a date digit by digit (e.g. the year) doesn't ask the API for every digit.
    let current = true
    const timer = setTimeout(async () => {
      try {
        const response = await api.api.postApiRequestsCheck({ account, startDate, endDate })
        if (current) setCost({ check: response.data, errors: [] })
      } catch (failed) {
        const errors = await errorMessages(failed)
        if (current) setCost({ errors })
      }
    }, 300)
    // Runs when a field changes again: the old answer is no longer wanted.
    return () => {
      current = false
      clearTimeout(timer)
    }
  }, [account, startDate, endDate])

  const check = cost?.check
  // The check found something wrong (e.g. not enough holiday): sending would only give the same error.
  const hasErrors = (check?.errors.length ?? 0) > 0

  return (
    <>
      <h2>Request holiday</h2>
      {result?.sent && <p role="status">Request sent. You can follow it in My requests.</p>}
      {result?.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}

      <Form method="post" aria-label="Request holiday">
        <div className="row">
          <label>
            Start date <input name="startDate" type="date" required value={startDate} onChange={(e) => setStartDate(e.target.value)} />
          </label>
          <label>
            {/* After a click in the calendar, the cursor goes here: most holidays are longer than one day. */}
            End date{' '}
            <input
              name="endDate"
              type="date"
              required
              value={endDate}
              onChange={(e) => setEndDate(e.target.value)}
              autoFocus={date !== undefined}
            />
          </label>
          <label>
            Account{' '}
            <select name="account" value={account} onChange={(e) => setAccount(e.target.value)}>
              {accounts.map((a) => (
                <option key={a.key} value={a.key}>
                  {a.label} ({usableNow(balances, a.key, today()).toFixed(2)} hours left)
                </option>
              ))}
            </select>
          </label>
        </div>

        {/* The cost and any warnings, before the request is sent. They change by themselves while the dates are
            filled in, so aria-live makes a screen reader read them out. The box is always there, also when empty:
            a screen reader only notices changes in a live box that already exists. */}
        <div aria-live="polite">
          {check && <p>Cost: {check.hours.toFixed(2)} hours</p>}
          {check?.warnings.map((warning) => (
            <p key={warning}>
              <strong>Warning:</strong> {warning}
            </p>
          ))}
        </div>
        {/* What is wrong. role="alert" is read out by itself, so it stays outside the live box (or it is read twice). */}
        {[...(check?.errors ?? []), ...(cost?.errors ?? [])].map((error) => (
          <p role="alert" key={error}>
            {error}
          </p>
        ))}

        <button type="submit" disabled={busy || hasErrors}>
          Send request
        </button>
      </Form>

      {check && (
        <>
          <h3>Balance afterwards</h3>
          <BalanceTable balances={check.balancesAfter.filter((b) => b.account === account)} />
        </>
      )}
    </>
  )
}
