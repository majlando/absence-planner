import { expect, test } from 'vitest'
import { awayOn } from './HolidayOverviewPage.tsx'

const request = {
  userId: 'anna',
  name: 'Anna',
  startDate: '2026-08-03',
  endDate: '2026-08-07',
  status: 'Approved',
}

test('people away counts approved holiday only', () => {
  // Arrange: Anna is approved, Bo is pending on the same day.
  const pending = { ...request, userId: 'bo', name: 'Bo', status: 'Pending' }

  // Act
  const away = awayOn([request, pending], '2026-08-03')

  // Assert
  expect(away).toBe(1)
})
