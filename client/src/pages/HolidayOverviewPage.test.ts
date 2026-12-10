import { expect, test } from 'vitest'
import { monthName, statusOn } from './HolidayOverviewPage.tsx'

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

test('the month is shown in words', () => {
  expect(monthName('2027-02')).toBe('February 2027')
})
