import { api } from '../api/index.ts'

// Month helpers for the holiday overview and the calendar on the home page.
// A month is written yyyy-mm and a day yyyy-mm-dd. Such dates can be compared as text.

// A date shown the Danish way, day first: formatDate('2027-02-15') = '15-02-2027'. Empty when there is no date.
export function formatDate(date: string | null | undefined) {
  if (!date) return ''
  const [year, month, day] = date.split('-')
  return `${day}-${month}-${year}`
}

// Today as yyyy-mm-dd in local time ('sv-SE' happens to use that format).
export function today() {
  return new Date().toLocaleDateString('sv-SE')
}

// The month from the address, e.g. ?month=2026-08. Default is this month.
export function monthFrom(url: string) {
  const fromAddress = new URL(url).searchParams.get('month') ?? ''
  return /^\d{4}-\d{2}$/.test(fromAddress) ? fromAddress : thisMonth()
}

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

// The 12 months of the weeks 1–5 holiday year the month is in: September to August.
export function holidayYearMonths(month: string) {
  const [year, monthNumber] = month.split('-').map(Number)
  const september = `${monthNumber >= 9 ? year : year - 1}-09`
  return Array.from({ length: 12 }, (_, i) => addMonths(september, i))
}

// The month without the year, e.g. monthWithoutYear('2027-02') = 'February'.
export function monthWithoutYear(month: string) {
  const [year, monthNumber] = month.split('-').map(Number)
  return new Date(year, monthNumber - 1, 1).toLocaleDateString('en-GB', { month: 'long' })
}

// All days in the month.
export function daysOf(month: string) {
  const [year, monthNumber] = month.split('-').map(Number)
  const count = new Date(year, monthNumber, 0).getDate() // day 0 of next month = last day of this month
  return Array.from({ length: count }, (_, i) => `${month}-${String(i + 1).padStart(2, '0')}`)
}

// The month in weeks from Monday to Sunday. Empty strings fill the days before the 1st and after the last day.
export function weeksOf(month: string) {
  const days = daysOf(month)
  const blanksBefore = (new Date(`${days[0]}T00:00`).getDay() + 6) % 7 // Monday = 0
  const all = [...Array(blanksBefore).fill(''), ...days]
  while (all.length % 7 !== 0) all.push('')

  const weeks: string[][] = []
  for (let i = 0; i < all.length; i += 7) weeks.push(all.slice(i, i + 7))
  return weeks
}

export function isWeekend(day: string) {
  const weekday = new Date(`${day}T00:00`).getDay()
  return weekday === 0 || weekday === 6
}

// The statuses that make a day holiday. Withdrawn, rejected and cancelled requests free the days again.
const holidayStatuses = ['Pending', 'Approved', 'CancelRequested']

// The status of one person's holiday on one day, or undefined (no holiday).
// Holiday waiting to be cancelled is still approved holiday.
export function statusOn(requests: { userId: string; startDate: string; endDate: string; status: string }[], userId: string, day: string) {
  const status = requests.find(
    (r) => r.userId === userId && holidayStatuses.includes(r.status) && r.startDate <= day && day <= r.endDate,
  )?.status
  return status === 'CancelRequested' ? 'Approved' : status
}

// A public holiday or company day off, e.g. { date: '2026-12-25', name: 'Christmas Day' }.
export type DayOff = { date: string; name: string }

// Public holidays and company days off in the month. They cost no holiday, so they are shown like weekends.
export async function daysOffIn(month: string): Promise<DayOff[]> {
  const response = await api.api.getApiCalendar(Number(month.slice(0, 4)))
  return response.data.filter((d) => d.date.startsWith(month)).map((d) => ({ date: d.date, name: d.name }))
}

// The name of the day off, or undefined if the day is a normal day (weekends have no name).
export function dayOffName(daysOff: DayOff[], day: string) {
  return daysOff.find((d) => d.date === day)?.name
}
