// The home page: for employees it shows their holiday balance, a calendar, and the request form.
// For accountants and admins it shows how many requests are waiting for a decision.
import { Link, useActionData, useLoaderData, useSearchParams, type ActionFunctionArgs, type LoaderFunctionArgs } from 'react-router'
import { api, errorMessages, loaderError } from '../api/index.ts'
import type { BalanceResponse, RequestResponse } from '../api/ApiClient.ts'
import { BalanceTable, usableNow } from '../components/BalanceTable.tsx'
import { daysOffIn, monthFrom, today, type DayOff } from '../components/calendar.ts'
import { MonthCalendar } from '../components/MonthCalendar.tsx'
import { PageTitle } from '../components/PageTitle.tsx'
import { RequestForm, type RequestResult } from '../components/RequestForm.tsx'

// balances is null when no employment details are registered.
// waiting is only for the accountant and system owner logins: holiday requests and transfers waiting for a decision.
type HomeData = {
  role: string
  userId: string
  balances: BalanceResponse[] | null
  month: string
  requests: RequestResponse[]
  daysOff: DayOff[]
  waiting: number
}

// The logged-in user's own holiday balances, and their own holiday in a month (?month=yyyy-mm).
export async function homeLoader({ request }: LoaderFunctionArgs): Promise<HomeData | Response> {
  const month = monthFrom(request.url)
  try {
    const me = await api.api.getApiAuthMe()
    const data = { role: me.data.role, userId: me.data.id, balances: null, month, requests: [], daysOff: [], waiting: 0 }
    // The accountant and system owner logins have no holiday of their own. They see how many requests are waiting for them.
    if (me.data.role !== 'Employee') {
      const pending = await api.api.getApiRequestsPending()
      const transfers = await api.api.getApiTransfersPending()
      return { ...data, waiting: pending.data.length + transfers.data.length }
    }

    try {
      const balances = await api.api.getApiBalances(me.data.id)
      const requests = await api.api.getApiRequestsMine()
      return { ...data, balances: balances.data, requests: requests.data, daysOff: await daysOffIn(month) }
    } catch (failed) {
      // 404 means no employment details are registered yet.
      if (failed instanceof Response && failed.status === 404) return data
      throw failed
    }
  } catch (failed) {
    return loaderError(failed)
  }
}

// "Send request" in the request form. (The cost is checked by the form itself, while the dates are filled in.)
export async function homeAction({ request }: ActionFunctionArgs): Promise<RequestResult> {
  const form = await request.formData()
  try {
    await api.api.postApiRequests({
      account: String(form.get('account')),
      startDate: String(form.get('startDate')),
      endDate: String(form.get('endDate')),
    })
  } catch (failed) {
    // 404 means no employment details are registered yet.
    if (failed instanceof Response && failed.status === 404) return { errors: ['No employment registered'] }
    return { errors: await errorMessages(failed) }
  }
  return { errors: [], sent: true }
}

export function HomePage() {
  const { role, userId, balances, month, requests, daysOff, waiting } = useLoaderData() as HomeData
  const result = useActionData() as RequestResult | undefined
  // A day clicked in the calendar (?date=yyyy-mm-dd) fills in the form, until the request is sent.
  const clicked = useSearchParams()[0].get('date') ?? undefined
  const date = result?.sent ? undefined : clicked

  if (role !== 'Employee') {
    return (
      <>
        <PageTitle text="Home" />
        <h1>Welcome</h1>
        {/* The short answer first: is there anything to decide? */}
        <div className="tiles">
          <p className="tile">
            <strong>{waiting}</strong>
            <Link to="/requests/pending">{waiting === 1 ? 'request waits' : 'requests wait'} for a decision</Link>
          </p>
        </div>
        <p>
          This is the {role === 'Admin' ? 'system owner' : 'accountant'} login. Your own holiday is on your employee login.
        </p>
      </>
    )
  }

  if (!balances) {
    return (
      <>
        <PageTitle text="Home" />
        <h1>My holiday</h1>
        <p>No employment registered</p>
      </>
    )
  }

  return (
    <>
      <PageTitle text="Home" />
      <h1>My holiday</h1>
      {/* The short answer first: how much holiday can I take today? */}
      <div className="tiles">
        <p className="tile">
          <strong>{usableNow(balances, 'Weeks1To5', today()).toFixed(2)}</strong>
          <span>
            hours you can use now
            <br />
            Weeks 1–5
          </span>
        </p>
        <p className="tile">
          <strong>{usableNow(balances, 'Week6', today()).toFixed(2)}</strong>
          <span>
            hours you can use now
            <br />
            Week 6
          </span>
        </p>
      </div>
      {/* Then the calendar with the request form under it, and the details per holiday year last. */}
      <MonthCalendar month={month} userId={userId} requests={requests} daysOff={daysOff} />
      {/* A new key resets the form: after a request is sent (the list grows by one) or when another day is clicked. */}
      <RequestForm key={`${requests.length}-${date}`} balances={balances} date={date} result={result} />
      <h2>Holiday years</h2>
      <BalanceTable balances={balances} />
    </>
  )
}
