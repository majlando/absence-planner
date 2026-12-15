import { expect, test } from 'vitest'
import { formatDate, holidayYearMonths, monthName, statusOn, weeksOf } from './calendar.ts'

const request = {
  userId: 'anna',
  name: 'Anna',
  startDate: '2026-08-03',
  endDate: '2026-08-07',
  status: 'Approved',
}

test('a day inside a request has its status', () => {
  expect(statusOn([request], 'anna', '2026-08-03')).toBe('Approved')
  expect(statusOn([request], 'anna', '2026-08-08')).toBeUndefined() // the day after
})

test('a withdrawn, rejected or cancelled request is not holiday', () => {
  // Arrange: the week was withdrawn, then two days of it were requested again.
  const withdrawn = { ...request, status: 'Withdrawn' }
  const again = { ...request, startDate: '2026-08-05', endDate: '2026-08-06', status: 'Pending' }

  // Act and assert
  expect(statusOn([withdrawn, again], 'anna', '2026-08-03')).toBeUndefined()
  expect(statusOn([withdrawn, again], 'anna', '2026-08-05')).toBe('Pending')
})

test('the month is shown in words', () => {
  expect(monthName('2027-02')).toBe('February 2027')
})

test('a month is split into weeks from Monday to Sunday', () => {
  // Act: 1 December 2026 is a Tuesday. 1 February 2027 is a Monday.
  const december = weeksOf('2026-12')
  const february = weeksOf('2027-02')

  // Assert
  expect(december[0]).toEqual(['', '2026-12-01', '2026-12-02', '2026-12-03', '2026-12-04', '2026-12-05', '2026-12-06'])
  expect(december).toHaveLength(5)
  expect(december[4]).toEqual(['2026-12-28', '2026-12-29', '2026-12-30', '2026-12-31', '', '', ''])
  expect(february[0][0]).toBe('2027-02-01')
  expect(february).toHaveLength(4)
})

test('the holiday year runs from September to August', () => {
  // Act: February 2027 is in the holiday year that starts in September 2026.
  const months = holidayYearMonths('2027-02')

  // Assert
  expect(months).toHaveLength(12)
  expect(months[0]).toBe('2026-09')
  expect(months[11]).toBe('2027-08')
})

test('a date is shown the Danish way, day first', () => {
  expect(formatDate('2027-02-15')).toBe('15-02-2027')
  expect(formatDate(null)).toBe('') // e.g. no end date
})
