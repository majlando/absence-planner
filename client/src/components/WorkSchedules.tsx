import type { ScheduleResponse } from '../api/ApiClient.ts'
import { formatDate } from './calendar.ts'

// A user's work schedules: hours per weekday.
// Used by both the employee page (accounting) and the "My profile" page.

export const weekdays = [
  { key: 'monday', label: 'Monday' },
  { key: 'tuesday', label: 'Tuesday' },
  { key: 'wednesday', label: 'Wednesday' },
  { key: 'thursday', label: 'Thursday' },
  { key: 'friday', label: 'Friday' },
] as const

// Hours in a whole week, e.g. 37 for the default schedule.
export function weekHours(schedule: ScheduleResponse) {
  return weekdays.reduce((sum, day) => sum + schedule[day.key], 0)
}

export function WorkSchedules({ schedules }: { schedules: ScheduleResponse[] }) {
  return (
    <>
      <p>Hours per weekday. A schedule is used from its start date until the next one starts.</p>
      <div className="scroll">
        <table>
          <thead>
            <tr>
              <th>Start date</th>
              {weekdays.map((day) => (
                <th key={day.key} className="num">
                  {day.label}
                </th>
              ))}
              <th className="num">Total</th>
            </tr>
          </thead>
          <tbody>
            {schedules.map((schedule) => (
              <tr key={schedule.startDate}>
                <td>{formatDate(schedule.startDate)}</td>
                {weekdays.map((day) => (
                  <td key={day.key} className="num">
                    {schedule[day.key]}
                  </td>
                ))}
                <td className="num">{weekHours(schedule)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}
