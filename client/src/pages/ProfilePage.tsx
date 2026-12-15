// My profile: the logged-in user's own employment details and work schedules (read-only).
import { Link, useLoaderData } from 'react-router'
import { api, loaderError } from '../api/index.ts'
import type { EmployeeDetailsResponse } from '../api/ApiClient.ts'
import { formatDate } from '../components/calendar.ts'
import { PageTitle } from '../components/PageTitle.tsx'
import { WorkSchedules } from '../components/WorkSchedules.tsx'

// details is null when none are registered.
type ProfileData = { role: string; details: EmployeeDetailsResponse | null }

// The logged-in user's own employment details.
export async function profileLoader(): Promise<ProfileData | Response> {
  try {
    const me = await api.api.getApiAuthMe()
    // The accountant and system owner logins have no employment details. They come here to change their password.
    if (me.data.role !== 'Employee') return { role: me.data.role, details: null }

    const response = await api.api.getApiEmployees(me.data.id)
    return { role: me.data.role, details: response.data }
  } catch (failed) {
    // 404 means no employment details are registered yet.
    if (failed instanceof Response && failed.status === 404) return { role: 'Employee', details: null }
    return loaderError(failed)
  }
}

export function ProfilePage() {
  const { role, details } = useLoaderData() as ProfileData

  return (
    <>
      <PageTitle text="My profile" />
      <h1>My profile</h1>
      {details && (
        <>
          <dl className="facts">
            <dt>Name</dt>
            <dd>{details.name}</dd>
            <dt>Start date</dt>
            <dd>{formatDate(details.startDate)}</dd>
            <dt>End date</dt>
            <dd>{details.endDate ? formatDate(details.endDate) : 'None'}</dd>
          </dl>
          <h2>Work schedules</h2>
          <WorkSchedules schedules={details.schedules} />
        </>
      )}
      {!details && role === 'Employee' && <p>No employment registered</p>}
      <p>
        <Link to="/password">Change password</Link>
      </p>
    </>
  )
}
