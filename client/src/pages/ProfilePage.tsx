import { Link, redirect, useLoaderData } from 'react-router'
import { api } from '../api/index.ts'
import type { EmployeeDetailsResponse } from '../api/ApiClient.ts'
import { EmploymentDetails } from '../components/EmploymentDetails.tsx'

// The logged-in user's own employment details. null when none are registered.
export async function profileLoader() {
  try {
    const me = await api.api.getApiAuthMe()
    const response = await api.api.getApiEmployees(me.data.id)
    return response.data
  } catch (failed) {
    // 404 means no employment details are registered yet.
    if (failed instanceof Response && failed.status === 404) return null
    return redirect('/login')
  }
}

export function ProfilePage() {
  const details = useLoaderData() as EmployeeDetailsResponse | null

  return (
    <>
      <h1>My profile</h1>
      {details ? <EmploymentDetails details={details} /> : <p>No employment registered</p>}
      <p>
        <Link to="/password">Change password</Link>
      </p>
    </>
  )
}
