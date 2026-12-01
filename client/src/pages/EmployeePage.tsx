import { Form, redirect, useActionData, useLoaderData, type ActionFunctionArgs, type LoaderFunctionArgs } from 'react-router'
import { api, errorMessages } from '../api/index.ts'
import type { BalanceResponse, EmployeeDetailsResponse, EmployeeResponse } from '../api/ApiClient.ts'
import { accounts, BalanceTable } from '../components/BalanceTable.tsx'
import { EmploymentDetails, weekdays } from '../components/EmploymentDetails.tsx'

// One user's employment details, for accounting and admins (/employees/:id).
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
  } catch {
    return redirect('/')
  }
}

// The page has four forms. The "intent" button value says which one was sent.
export async function employeeAction({ params, request }: ActionFunctionArgs) {
  const form = await request.formData()
  const userId = params.id!
  const startDate = String(form.get('startDate'))
  try {
    if (form.get('intent') === 'details') {
      const endDate = String(form.get('endDate')) || null // empty field = no end date
      await api.api.putApiEmployees(userId, { name: String(form.get('name')), startDate, endDate })
    } else if (form.get('intent') === 'schedule') {
      await api.api.postApiEmployeesSchedules(userId, {
        startDate,
        monday: Number(form.get('monday')),
        tuesday: Number(form.get('tuesday')),
        wednesday: Number(form.get('wednesday')),
        thursday: Number(form.get('thursday')),
        friday: Number(form.get('friday')),
        saturday: Number(form.get('saturday')),
        sunday: Number(form.get('sunday')),
      })
    } else if (form.get('intent') === 'entry') {
      await api.api.postApiBalancesEntries(userId, {
        account: String(form.get('account')),
        type: String(form.get('type')),
        date: String(form.get('date')),
        hours: Number(form.get('hours')),
      })
    } else {
      await api.api.postApiEmployeesSalaries(userId, { startDate, monthly: Number(form.get('monthly')) })
    }
  } catch (failed) {
    return { errors: await errorMessages(failed) }
  }
  return { errors: [], done: true }
}

export function EmployeePage() {
  const { employee, details, balances } = useLoaderData() as EmployeeData
  const result = useActionData() as { errors: string[]; done?: boolean } | undefined

  // The new schedule form starts with the newest schedule, so only the changes need typing.
  const newest = details?.schedules.at(-1)

  return (
    <>
      <h1>{employee.email}</h1>
      {result?.done && <p role="status">Saved</p>}
      {result?.errors.map((error) => (
        <p role="alert" key={error}>
          {error}
        </p>
      ))}

      {details ? <EmploymentDetails details={details} /> : <p>No employment registered</p>}
      {details && (
        <>
          <h2>Holiday balances</h2>
          <BalanceTable balances={balances} />
        </>
      )}

      <h2>Employment details</h2>
      <Form method="post" aria-label="Employment details">
        <label>
          Name <input name="name" defaultValue={details?.name} required />
        </label>
        <label>
          Start date <input name="startDate" type="date" defaultValue={details?.startDate} required />
        </label>
        <label>
          End date <input name="endDate" type="date" defaultValue={details?.endDate ?? ''} />
        </label>
        <button type="submit" name="intent" value="details">
          Save
        </button>
      </Form>

      {/* A schedule or salary needs employment details first. */}
      {details && (
        <>
          <h2>New work schedule</h2>
          <Form method="post" aria-label="New work schedule">
            <label>
              Start date <input name="startDate" type="date" required />
            </label>
            {weekdays.map((day) => (
              <label key={day.key}>
                {day.label}{' '}
                <input name={day.key} type="number" min={0} max={24} step={0.25} defaultValue={newest?.[day.key] ?? 0} required />
              </label>
            ))}
            <button type="submit" name="intent" value="schedule">
              Add schedule
            </button>
          </Form>

          <h2>New salary</h2>
          <Form method="post" aria-label="New salary">
            <label>
              Start date <input name="startDate" type="date" required />
            </label>
            <label>
              Monthly salary (DKK) <input name="monthly" type="number" min={1} step={0.01} required />
            </label>
            <button type="submit" name="intent" value="salary">
              Add salary
            </button>
          </Form>

          <h2>Opening balance or correction</h2>
          <p>In hours. A negative number removes holiday. The date decides the holiday year.</p>
          <Form method="post" aria-label="Opening balance or correction">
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
            <button type="submit" name="intent" value="entry">
              Add
            </button>
          </Form>
        </>
      )}
    </>
  )
}
