import { Link, redirect, useLoaderData, type LoaderFunctionArgs } from 'react-router'
import { api } from '../api/index.ts'
import type { OverviewPerson, OverviewResponse } from '../api/ApiClient.ts'
import {
  addMonths,
  dayOffName,
  daysOf,
  daysOffIn,
  holidayYearMonths,
  isWeekend,
  monthFrom,
  monthName,
  monthWithoutYear,
  statusOn,
  type DayOff,
} from '../components/calendar.ts'

type OverviewData = { month: string; people: OverviewPerson[]; requests: OverviewResponse[]; daysOff: DayOff[] }

// The month comes from the address, e.g. /requests/overview?month=2026-08. Default is this month.
// Everyone logged in may see this page. If the call fails, the user is sent to the home page.
export async function holidayOverviewLoader({ request }: LoaderFunctionArgs) {
  const month = monthFrom(request.url)
  const days = daysOf(month)
  const period = { from: days[0], to: days[days.length - 1] }
  try {
    const people = await api.api.getApiRequestsPeople(period)
    const requests = await api.api.getApiRequests(period)
    return { month, people: people.data, requests: requests.data, daysOff: await daysOffIn(month) }
  } catch {
    return redirect('/')
  }
}

// How many people have approved holiday on the day.
export function awayOn(requests: OverviewResponse[], day: string) {
  const away = requests.filter((r) => r.status === 'Approved' && r.startDate <= day && day <= r.endDate)
  return new Set(away.map((r) => r.userId)).size
}

// Like the old system's "Månedsoversigt": everyone employed in the month, one column per day.
export function HolidayOverviewPage() {
  const { month, people, requests, daysOff } = useLoaderData() as OverviewData
  const days = daysOf(month)
  // Weekends, public holidays and company days off cost no holiday, so they are just shown in grey.
  const isOff = (day: string) => isWeekend(day) || dayOffName(daysOff, day) !== undefined

  return (
    <>
      <h1>Holiday overview {monthName(month)}</h1>
      <p className="pager">
        <Link to={`/requests/overview?month=${addMonths(month, -1)}`}>← Previous month</Link>
        <Link to={`/requests/overview?month=${addMonths(month, 1)}`}>Next month →</Link>
      </p>
      {/* Like the old system: a button for each month of the holiday year. */}
      <p className="months">
        {holidayYearMonths(month).map((m) => (
          <Link key={m} to={`/requests/overview?month=${m}`} className={m === month ? 'current' : undefined}>
            {monthWithoutYear(m)}
          </Link>
        ))}
      </p>
      <p>
        <span className="approved">A</span> Approved <span className="pending">P</span> Pending{' '}
        <span className="off">&nbsp;&nbsp;</span> Weekend or day off. The last row shows how many are away (approved)
        each day.
      </p>

      {people.length === 0 ? (
        <p>No employees this month</p>
      ) : (
        // A wrapper, so the 31 day columns can scroll sideways on a phone.
        <div className="scroll">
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
              {people.map(({ userId, name }) => (
                <tr key={userId}>
                  <td>{name}</td>
                  {days.map((day) => {
                    if (isOff(day)) return <td key={day} className="off" title={dayOffName(daysOff, day)}></td>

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
                  <th key={day}>{isOff(day) ? '' : awayOn(requests, day) || ''}</th>
                ))}
              </tr>
            </tfoot>
          </table>
        </div>
      )}
    </>
  )
}
