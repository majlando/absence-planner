import { expect, test } from 'vitest'
import { statusOn } from './HolidayOverviewPage.tsx'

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
  expect(statusOn([request], 'anna', '2026-08-08')).toBeUndefined() // the day after
})
