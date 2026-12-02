import { expect, test } from 'vitest'
import { addMonths, daysOf, statusOn } from './HolidayOverviewPage.tsx'

test('a month has all its days', () => {
  expect(daysOf('2026-02')).toHaveLength(28)
  expect(daysOf('2028-02')).toHaveLength(29) // leap year
  expect(daysOf('2026-08')[0]).toBe('2026-08-01')
  expect(daysOf('2026-08')[30]).toBe('2026-08-31')
})

test('previous and next month also cross the year', () => {
  expect(addMonths('2026-08', 1)).toBe('2026-09')
  expect(addMonths('2026-12', 1)).toBe('2027-01')
  expect(addMonths('2026-01', -1)).toBe('2025-12')
})

const request = {
  id: '1',
  userId: 'anna',
  name: 'Anna',
  account: 'Weeks1To5',
  startDate: '2026-08-03',
  endDate: '2026-08-07',
  hours: 37,
  status: 'Approved',
  comment: null,
}

test('a day inside a request has its status', () => {
  expect(statusOn([request], 'anna', '2026-08-03')).toBe('Approved')
  expect(statusOn([request], 'anna', '2026-08-07')).toBe('Approved')
})

test('a day outside the requests, or for someone else, has no status', () => {
  expect(statusOn([request], 'anna', '2026-08-08')).toBeUndefined()
  expect(statusOn([request], 'bo', '2026-08-03')).toBeUndefined()
})
