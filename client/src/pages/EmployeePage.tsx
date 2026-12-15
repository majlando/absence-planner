// One employee's page for accounting: employment details, work schedules, holiday balances.
// Three forms: edit details, add a schedule, and add an opening balance or correction.
import { useEffect, useRef } from 'react'
import { Form, redirect, useActionData, useLoaderData, useNavigation, type ActionFunctionArgs, type LoaderFunctionArgs } from 'react-router'
import { api, errorMessages, loaderError } from '../api/index.ts'
import type { BalanceResponse, EmployeeDetailsResponse, EmployeeResponse } from '../api/ApiClient.ts'
import { accounts, BalanceTable } from '../components/BalanceTable.tsx'
import { PageTitle } from '../components/PageTitle.tsx'
import { weekdays, WorkSchedules } from '../components/WorkSchedules.tsx'

// details is null when the user has no employment details yet. Then balances is empty.
type EmployeeData = { employee: EmployeeResponse; details: EmployeeDetailsResponse | null; balances: BalanceResponse[] }

export async function employeeLoader({ params }: LoaderFunctionArgs) {
  try {
    // Only accounting and admins may read the list, so this also checks the role.
    const all = await api.api.getApiEmployeesAll()
    const employee = all.data.find((e) => e.userId === params.id)
    if (!employee) return redirect('/employees')

    const details = employee.name ? (await api.api.getApiEmployees(employee.userId)).data : null
    const balances = details ? (await api.api.getApiBalances(employee.userId)).data : []
    return { employee, details, balances }
  } catch (failed) {
    return loaderError(failed)
  }
}

// What the action returns. intent shows which form was submitted, so its message shows under that form.
type ActionResult = { intent: string; errors: string[]; done?: boolean }

// The "intent" button value shows which of the three forms was submitted.
export async function employeeAction({ params, request }: ActionFunctionArgs): Promise<ActionResult> {
  const form = await request.formData()
  const userId = params.id!
  const intent = String(form.get('intent'))
  const startDate = String(form.get('startDate'))
  try {
    if (intent === 'details') {
      const endDate = String(form.get('endDate')) || null // empty field = no end date
      await api.api.putApiEmployees(userId, { name: String(form.get('name')), startDate, endDate })
    } else if (intent === 'schedule') {
      await api.api.postApiEmployeesSchedules(userId, {
        startDate,
        monday: Number(form.get('monday')),
        tuesday: Number(form.get('tuesday')),
        wednesday: Number(form.get('wednesday')),
        thursday: Number(form.get('thursday')),
        friday: Number(form.get('friday')),
      })
    } else {
      await api.api.postApiBalancesEntries(userId, {
        account: String(form.get('account')),
        type: String(form.get('type')),
        date: String(form.get('date')),
        hours: Number(form.get('hours')),
      })
    }
  } catch (failed) {
    return { intent, errors: await errorMessages(failed) }
  }
  return { intent, errors: [], done: true }
}

// "Saved" or the errors, under the form that was submitted (at the top of this long page they'd be out of view).
function Messages({ result, intent }: { result: ActionResult | undefined; intent: string }) {
  if (result?.intent !== intent) return null
  return (
    <>
      {result.done && <p role="status">Saved</p>}
      {result.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}
    </>
  )
}

export function EmployeePage() {
  const { employee, details, balances } = useLoaderData() as EmployeeData
  const result = useActionData() as ActionResult | undefined
  // True while submitting: the buttons are disabled, so a double-click doesn't submit twice.
  const busy = useNavigation().state === 'submitting'

  // After a schedule or a balance entry is saved, its form is cleared, so it can't be added twice by mistake.
  // If saving fails, the form keeps what was typed, so it can be fixed.
  const scheduleForm = useRef<HTMLFormElement>(null)
  const entryForm = useRef<HTMLFormElement>(null)
  useEffect(() => {
    if (!result?.done) return
    if (result.intent === 'schedule') scheduleForm.current?.reset()
    if (result.intent === 'entry') entryForm.current?.reset()
  }, [result])

  // The new schedule form starts with the newest schedule, so only the changes need typing.
  const newest = details?.schedules.at(-1)

  return (
    <>
      <PageTitle text={employee.name ?? 'New employee'} />
      <h1>{employee.name ?? 'New employee'}</h1>
      <p>{employee.email}</p>

      {/* Each part of the page: what is saved now, then the form that changes it. */}
      <h2>Employment details</h2>
      {!details && <p>No employment registered. Fill in the details to register it.</p>}
      <Form method="post" aria-label="Employment details">
        <div className="row">
          <label>
            Name <input name="name" defaultValue={details?.name} required />
          </label>
          <label>
            Start date <input name="startDate" type="date" defaultValue={details?.startDate} required />
          </label>
          <label>
            End date <input name="endDate" type="date" defaultValue={details?.endDate ?? ''} />
          </label>
        </div>
        <button type="submit" name="intent" value="details" disabled={busy}>
          Save
        </button>
      </Form>
      <Messages result={result} intent="details" />

      {/* A schedule or a balance entry needs employment details first. */}
      {details && (
        <>
          <h2>Work schedules</h2>
          <WorkSchedules schedules={details.schedules} />
          <h3>New work schedule</h3>
          <Form method="post" aria-label="New work schedule" ref={scheduleForm}>
            {/* The start date, then Monday to Friday side by side, like a week. */}
            <div className="row">
              <label>
                Start date <input name="startDate" type="date" required />
              </label>
              {weekdays.map((day) => (
                <label key={day.key}>
                  {day.label}{' '}
                  <input name={day.key} type="number" min={0} max={24} step={0.25} defaultValue={newest?.[day.key] ?? 0} required />
                </label>
              ))}
            </div>
            <button type="submit" name="intent" value="schedule" disabled={busy}>
              Add schedule
            </button>
          </Form>
          <Messages result={result} intent="schedule" />

          <h2>Holiday balances</h2>
          <BalanceTable balances={balances} />
          <h3>Opening balance or correction</h3>
          <p>In hours. A negative number removes holiday. The date decides the holiday year.</p>
          <Form method="post" aria-label="Opening balance or correction" ref={entryForm}>
            <div className="row">
              <label>
                Account{' '}
                <select name="account">
                  {accounts.map((a) => (
                    <option key={a.key} value={a.key}>
                      {a.label}
                    </option>
                  ))}
                </select>
              </label>
              <label>
                Type{' '}
                <select name="type">
                  <option value="Opening">Opening balance</option>
                  <option value="Correction">Correction</option>
                </select>
              </label>
              <label>
                Date <input name="date" type="date" required />
              </label>
              <label>
                Hours <input name="hours" type="number" step={0.01} required />
              </label>
            </div>
            <button type="submit" name="intent" value="entry" disabled={busy}>
              Add
            </button>
          </Form>
          <Messages result={result} intent="entry" />
        </>
      )}
    </>
  )
}
