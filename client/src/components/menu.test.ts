import { expect, test } from 'vitest'
import { menuFor } from './menu.ts'

test('employee does not see the admin or accounting pages', () => {
  // Act
  const labels = menuFor('Employee').map((item) => item.label)

  // Assert
  expect(labels).toEqual(['Home', 'My requests', 'Transfer holiday', 'Holiday overview', 'My profile'])
})

test('the accountant login has no own requests, because it has no employment', () => {
  // Act
  const labels = menuFor('Accounting').map((item) => item.label)

  // Assert
  expect(labels).toEqual(['Home', 'Holiday overview', 'My profile', 'Employees', 'Balances', 'Pending requests'])
})
