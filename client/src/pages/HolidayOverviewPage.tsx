// Holiday overview: everyone's holiday in a month, one column per day (like the old system's "Månedsoversigt").
// Everyone who is logged in can see it.
import { Link, useLoaderData, type LoaderFunctionArgs } from 'react-router'
import { api, loaderError } from '../api/index.ts'
import type { OverviewPerson, OverviewResponse } from '../api/ApiClient.ts'
import {
  addMonths,
  dayOffName,
  daysOf,
  formatDate,
  daysOffIn,
  holidayYearMonths,
  isWeekend,
  monthFrom,
  monthName,
  monthWithoutYear,
  statusOn,
  today,
  type DayOff,
} from '../components/calendar.ts'
import { PageTitle } from '../components/PageTitle.tsx'

type OverviewData = { month: string; people: OverviewPerson[]; requests: OverviewResponse[]; daysOff: DayOff[] }

// The month comes from the address, e.g. /requests/overview?month=2026-08. Default is this month.
export async function holidayOverviewLoader({ request }: LoaderFunctionArgs) {
  const month = monthFrom(request.url)
  const days = daysOf(month)
  const period = { from: days[0], to: days[days.length - 1] }
  try {
    const people = await api.api.getApiRequestsPeople(period)
    const requests = await api.api.getApiRequests(period)
    return { month, people: people.data, requests: requests.data, daysOff: await daysOffIn(month) }
  } catch (failed) {
    return loaderError(failed)
  }
}

// How many people have approved holiday on the day.
export function awayOn(requests: OverviewResponse[], day: string) {
  const away = requests.filter((r) => r.status === 'Approved' && r.startDate <= day && day <= r.endDate)
  return new Set(away.map((r) => r.userId)).size
}

export function HolidayOverviewPage() {
  const { month, people, requests, daysOff } = useLoaderData() as OverviewData
  const days = daysOf(month)
  // Weekends, public holidays and company days off are grey: they cost no holiday.
  const isOff = (day: string) => isWeekend(day) || dayOffName(daysOff, day) !== undefined
  // The holiday status on a day, or undefined. Weekends and days off inside a request count too, so a bar carries on over them.
  const holidayOn = (userId: string, day: string | undefined) => (day ? statusOn(requests, userId, day) : undefined)

  return (
    <>
      <PageTitle text={`Holiday overview ${monthName(month)}`} />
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
      <p className="legend">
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
                  <th key={day} className={day === today() ? 'today' : undefined}>
                    {Number(day.slice(8))}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {people.map(({ userId, name }) => (
                <tr key={userId}>
                  <td>{name}</td>
                  {days.map((day, i) => {
                    const status = holidayOn(userId, day)
                    const off = isOff(day)
                    if (status !== 'Approved' && status !== 'Pending') {
                      return off ? <td key={day} className="off" title={dayOffName(daysOff, day)}></td> : <td key={day}></td>
                    }

                    // Days in a row join into one bar, like a Gantt chart. The letter is shown where the bar starts.
                    // A weekend or day off inside the holiday is part of the bar, but lighter: it costs no holiday.
                    const start = holidayOn(userId, days[i - 1]) !== status
                    const end = holidayOn(userId, days[i + 1]) !== status
                    const className = [status.toLowerCase(), start && 'start', end && 'end', off && 'free'].filter(Boolean).join(' ')
                    return (
                      <td
                        key={day}
                        className={off ? 'bar off' : 'bar'}
                        title={off ? dayOffName(daysOff, day) : `${name} ${formatDate(day)}: ${status}`}
                      >
                        <span className={className}>{start ? status[0] : ''}</span>
                      </td>
                    )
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
