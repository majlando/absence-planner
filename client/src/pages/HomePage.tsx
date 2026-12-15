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
    // The accountant and system owner logins have no holiday of their own. They see how much waits for them.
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

// The request form has two buttons: "Check cost" and "Send request". The "intent" button value says which one.
export async function homeAction({ request }: ActionFunctionArgs): Promise<RequestResult> {
  const form = await request.formData()
  const newRequest = {
    account: String(form.get('account')),
    startDate: String(form.get('startDate')),
    endDate: String(form.get('endDate')),
  }
  try {
    if (form.get('intent') === 'send') {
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
        {/* The short answer first: is there anything to decide? A tile like "hours you can use now" for employees. */}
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
      {/* The short answer first: how much holiday can I take today? Tiles like on businessesbjerg.com. */}
      <div className="tiles">
        <p className="tile">
          <strong>{usableNow(balances, 'Weeks1To5', today()).toFixed(2)}</strong>
          <span>
            hours you can use now
            <br />
            Weeks 1–5
          </span>
        </p>
        <p className="tile week6">
          <strong>{usableNow(balances, 'Week6', today()).toFixed(2)}</strong>
          <span>
            hours you can use now
            <br />
            Week 6
          </span>
        </p>
      </div>
      {/* Then the calendar and, right under it, the form to request holiday. The details per holiday year come last. */}
      <MonthCalendar month={month} userId={userId} requests={requests} daysOff={daysOff} />
      <RequestForm balances={balances} date={date} requestCount={requests.length} result={result} />
      <h2>Holiday years</h2>
      <BalanceTable balances={balances} />
    </>
  )
}
