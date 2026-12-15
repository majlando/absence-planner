import { useLoaderData, type LoaderFunctionArgs } from 'react-router'
import { api, loaderError } from '../api/index.ts'
import type { BalanceResponse, RequestResponse } from '../api/ApiClient.ts'
import { BalanceTable, usableNow } from '../components/BalanceTable.tsx'
import { daysOffIn, monthFrom, today, type DayOff } from '../components/calendar.ts'
import { MonthCalendar } from '../components/MonthCalendar.tsx'
import { PageTitle } from '../components/PageTitle.tsx'

// balances is null when no employment details are registered.
type HomeData = {
  role: string
  userId: string
  balances: BalanceResponse[] | null
  month: string
  requests: RequestResponse[]
  daysOff: DayOff[]
}

// The logged-in user's own holiday balances, and their own holiday in a month (?month=yyyy-mm).
export async function homeLoader({ request }: LoaderFunctionArgs): Promise<HomeData | Response> {
  const month = monthFrom(request.url)
  try {
    const me = await api.api.getApiAuthMe()
    const data = { role: me.data.role, userId: me.data.id, balances: null, month, requests: [], daysOff: [] }
    // The accountant and system owner logins have no holiday of their own.
    if (me.data.role !== 'Employee') return data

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

export function HomePage() {
  const { role, userId, balances, month, requests, daysOff } = useLoaderData() as HomeData

  if (role !== 'Employee') {
    return (
      <>
        <PageTitle text="Home" />
        <h1>Welcome</h1>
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
          <strong>{usableNow(balances, 'Weeks1To5', today()).toFixed(2)}</strong> hours you can use now, weeks 1–5
        </p>
        <p className="tile week6">
          <strong>{usableNow(balances, 'Week6', today()).toFixed(2)}</strong> hours you can use now, week 6
        </p>
      </div>
      <BalanceTable balances={balances} />
      <MonthCalendar month={month} userId={userId} requests={requests} daysOff={daysOff} />
    </>
  )
}
