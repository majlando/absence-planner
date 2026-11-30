import type { EmployeeDetailsResponse, ScheduleResponse } from '../api/ApiClient.ts'

// Shows a user's employment details, work schedules and salaries.
// Used by both the employee page (accounting) and the "My profile" page.

export const weekdays = [
  { key: 'monday', label: 'Monday' },
  { key: 'tuesday', label: 'Tuesday' },
  { key: 'wednesday', label: 'Wednesday' },
  { key: 'thursday', label: 'Thursday' },
  { key: 'friday', label: 'Friday' },
  { key: 'saturday', label: 'Saturday' },
  { key: 'sunday', label: 'Sunday' },
] as const

// Hours in a whole week, e.g. 37 for the default schedule.
export function weekHours(schedule: ScheduleResponse) {
  return weekdays.reduce((sum, day) => sum + schedule[day.key], 0)
}

export function EmploymentDetails({ details }: { details: EmployeeDetailsResponse }) {
  return (
    <>
      <p>Name: {details.name}</p>
      <p>Start date: {details.startDate}</p>
      <p>End date: {details.endDate ?? 'None'}</p>

      <h2>Work schedules</h2>
      <p>Hours per weekday. A schedule is used from its start date until the next one starts.</p>
      <table>
        <thead>
          <tr>
            <th>Start date</th>
            {weekdays.map((day) => (
              <th key={day.key}>{day.label}</th>
            ))}
            <th>Total</th>
          </tr>
        </thead>
        <tbody>
          {details.schedules.map((schedule) => (
            <tr key={schedule.startDate}>
              <td>{schedule.startDate}</td>
              {weekdays.map((day) => (
                <td key={day.key}>{schedule[day.key]}</td>
              ))}
              <td>{weekHours(schedule)}</td>
            </tr>
          ))}
        </tbody>
      </table>

      <h2>Salaries</h2>
      <p>Monthly salary in DKK. A salary is used from its start date until the next one starts.</p>
      <table>
        <thead>
          <tr>
            <th>Start date</th>
            <th>Monthly</th>
          </tr>
        </thead>
        <tbody>
          {details.salaries.map((salary) => (
            <tr key={salary.startDate}>
              <td>{salary.startDate}</td>
              <td>{salary.monthly} DKK</td>
            </tr>
          ))}
        </tbody>
      </table>
    </>
  )
}
