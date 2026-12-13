import { redirect, useLoaderData } from 'react-router'
import { api } from '../api/index.ts'
import type { BalanceResponse } from '../api/ApiClient.ts'
import { BalanceTable } from '../components/BalanceTable.tsx'

// balances is null when no employment details are registered.
type HomeData = { role: string; balances: BalanceResponse[] | null }

// The logged-in user's own holiday balances.
export async function homeLoader(): Promise<HomeData | Response> {
  try {
    const me = await api.api.getApiAuthMe()
    // The accountant and system owner logins have no holiday of their own.
    if (me.data.role !== 'Employee') return { role: me.data.role, balances: null }

    const response = await api.api.getApiBalances(me.data.id)
    return { role: me.data.role, balances: response.data }
  } catch (failed) {
    // 404 means no employment details are registered yet.
    if (failed instanceof Response && failed.status === 404) return { role: 'Employee', balances: null }
    return redirect('/login')
  }
}

export function HomePage() {
  const { role, balances } = useLoaderData() as HomeData

  if (role !== 'Employee') {
    return (
      <>
        <h1>Welcome</h1>
        <p>
          This is the {role === 'Admin' ? 'system owner' : 'accountant'} login. Your own holiday is on your employee login.
        </p>
      </>
    )
  }

  return (
    <>
      <h1>My holiday</h1>
      {balances ? <BalanceTable balances={balances} /> : <p>No employment registered</p>}
    </>
  )
}
