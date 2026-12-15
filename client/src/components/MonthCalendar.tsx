import { Link } from 'react-router'
import type { RequestResponse } from '../api/ApiClient.ts'
import { addMonths, dayOffName, formatDate, isWeekend, monthName, statusOn, today, weeksOf, type DayOff } from './calendar.ts'

type Props = { month: string; userId: string; requests: RequestResponse[]; daysOff: DayOff[] }

// The user's own holiday in a month, Monday to Sunday (like the old system's "Fraværsregistrering").
export function MonthCalendar({ month, userId, requests, daysOff }: Props) {
  const isOff = (day: string) => isWeekend(day) || dayOffName(daysOff, day) !== undefined
  const weeks = weeksOf(month)
  // Approved holiday days this month. Days off cost no holiday, so they don't count.
  const holidayDays = weeks.flat().filter((day) => day && !isOff(day) && statusOn(requests, userId, day) === 'Approved')

  return (
    <>
      <h2>{monthName(month)}</h2>
      <p className="pager">
        <Link to={`/?month=${addMonths(month, -1)}`}>← Previous month</Link>
        <Link to={`/?month=${addMonths(month, 1)}`}>Next month →</Link>
      </p>
      <div className="scroll">
        <table className="calendar">
          <thead>
            <tr>
              {['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'].map((name) => (
                <th key={name}>{name}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {weeks.map((week) => (
              <tr key={week.find((day) => day)}>
                {week.map((day, i) => {
                  if (!day) return <td key={i} className="off"></td>

                  const status = isOff(day) ? undefined : statusOn(requests, userId, day)
                  // A free work day from today on: clicking it fills in the request form below.
                  const canRequest = !isOff(day) && !status && day >= today()
                  const className = [
                    isOff(day) && 'off',
                    status === 'Approved' && 'approved',
                    status === 'Pending' && 'pending',
                    day === today() && 'today',
                  ]
                    .filter(Boolean)
                    .join(' ')
                  return (
                    <td key={day} className={className || undefined}>
                      {canRequest ? (
                        <Link to={`/?month=${month}&date=${day}`} title={`Request holiday from ${formatDate(day)}`}>
                          {Number(day.slice(8))}
                        </Link>
                      ) : (
                        Number(day.slice(8))
                      )}
                      {status === 'Approved' && <small>Holiday</small>}
                      {status === 'Pending' && <small>Pending</small>}
                      {/* e.g. "Christmas Day", written in the box so phones show it too */}
                      {dayOffName(daysOff, day) && <small>{dayOffName(daysOff, day)}</small>}
                    </td>
                  )
                })}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p>Holiday this month: {holidayDays.length} days. Click a day to request holiday from it.</p>
    </>
  )
}
