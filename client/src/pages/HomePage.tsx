import { redirect, useLoaderData } from 'react-router'
import { api } from '../api/index.ts'
import type { BalanceResponse } from '../api/ApiClient.ts'
import { BalanceTable } from '../components/BalanceTable.tsx'

// The logged-in user's own holiday balances. null when no employment details are registered.
export async function homeLoader() {
  try {
    const me = await api.api.getApiAuthMe()
    const response = await api.api.getApiBalances(me.data.id)
    return response.data
  } catch (failed) {
    // 404 means no employment details are registered yet.
    if (failed instanceof Response && failed.status === 404) return null
    return redirect('/login')
  }
}

export function HomePage() {
  const balances = useLoaderData() as BalanceResponse[] | null

  return (
    <>
      <h1>My holiday</h1>
      {balances ? <BalanceTable balances={balances} /> : <p>No employment registered</p>}
    </>
  )
}
