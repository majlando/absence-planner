import { Link, redirect, useLoaderData, type LoaderFunctionArgs } from 'react-router'
import { api } from '../api/index.ts'
import type { OverviewResponse } from '../api/ApiClient.ts'

// The month comes from the address, e.g. /requests/overview?month=2026-08. Default is this month.
// Everyone logged in may see this page. If the call fails, the user is sent to the home page.
export async function holidayOverviewLoader({ request }: LoaderFunctionArgs) {
  const fromAddress = new URL(request.url).searchParams.get('month') ?? ''
  const month = /^\d{4}-\d{2}$/.test(fromAddress) ? fromAddress : thisMonth()
  const days = daysOf(month)
  try {
    const response = await api.api.getApiRequests({ from: days[0], to: days[days.length - 1] })
    return { month, requests: response.data }
  } catch {
    return redirect('/')
  }
}

// This month as yyyy-mm.
function thisMonth() {
  const today = new Date()
  return `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, '0')}`
}

// The month "step" months later (or earlier, if step is negative), e.g. addMonths('2026-12', 1) = '2027-01'.
export function addMonths(month: string, step: number) {
  const [year, monthNumber] = month.split('-').map(Number)
  const date = new Date(year, monthNumber - 1 + step, 1)
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}`
}

// The month in words, e.g. monthName('2027-02') = 'February 2027'.
export function monthName(month: string) {
  const [year, monthNumber] = month.split('-').map(Number)
  return new Date(year, monthNumber - 1, 1).toLocaleDateString('en-GB', { month: 'long', year: 'numeric' })
}

// All days in the month as yyyy-mm-dd.
export function daysOf(month: string) {
  const [year, monthNumber] = month.split('-').map(Number)
  const count = new Date(year, monthNumber, 0).getDate() // day 0 of next month = last day of this month
  return Array.from({ length: count }, (_, i) => `${month}-${String(i + 1).padStart(2, '0')}`)
}

// "Approved", "Pending" or undefined (no holiday) for one person on one day.
// yyyy-mm-dd dates can be compared as text.
export function statusOn(requests: OverviewResponse[], userId: string, day: string) {
  return requests.find((r) => r.userId === userId && r.startDate <= day && day <= r.endDate)?.status
}

// How many people have approved holiday on the day.
export function awayOn(requests: OverviewResponse[], day: string) {
  const away = requests.filter((r) => r.status === 'Approved' && r.startDate <= day && day <= r.endDate)
  return new Set(away.map((r) => r.userId)).size
}

function isWeekend(day: string) {
  const weekday = new Date(`${day}T00:00`).getDay()
  return weekday === 0 || weekday === 6
}

export function HolidayOverviewPage() {
  const { month, requests } = useLoaderData() as { month: string; requests: OverviewResponse[] }
  const days = daysOf(month)
  // One row per person with holiday in the month.
  const people = [...new Map(requests.map((r) => [r.userId, r.name]))]

  return (
    <>
      <h1>Holiday overview {monthName(month)}</h1>
      <p className="pager">
        <Link to={`/requests/overview?month=${addMonths(month, -1)}`}>← Previous month</Link>
        <Link to={`/requests/overview?month=${addMonths(month, 1)}`}>Next month →</Link>
      </p>
      <p>
        <span className="approved">A</span> Approved <span className="pending">P</span> Pending{' '}
        <span className="weekend">&nbsp;&nbsp;</span> Weekend. The last row shows how many are away (approved) each day.
      </p>

      {people.length === 0 ? (
        <p>No holiday this month</p>
      ) : (
        <table className="overview">
          <thead>
            <tr>
              <th>Name</th>
              {days.map((day) => (
                <th key={day}>{Number(day.slice(8))}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {people.map(([userId, name]) => (
              <tr key={userId}>
                <td>{name}</td>
                {days.map((day) => {
                  // Weekends cost no holiday, so they are just shown in grey.
                  if (isWeekend(day)) return <td key={day} className="weekend"></td>

                  const status = statusOn(requests, userId, day)
                  if (status === 'Approved') return <td key={day} className="approved" title={`${name} ${day}: Approved`}>A</td>
                  if (status === 'Pending') return <td key={day} className="pending" title={`${name} ${day}: Pending`}>P</td>
                  return <td key={day}></td>
                })}
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr>
              <th>Away</th>
              {days.map((day) => (
                <th key={day}>{isWeekend(day) ? '' : awayOn(requests, day) || ''}</th>
              ))}
            </tr>
          </tfoot>
        </table>
      )}
    </>
  )
}
