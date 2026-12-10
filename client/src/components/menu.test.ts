import { expect, test } from 'vitest'
import { menuFor } from './menu.ts'

test('employee does not see the admin or accounting pages', () => {
  // Act
  const labels = menuFor('Employee').map((item) => item.label)

  // Assert
  expect(labels).toEqual(['Home', 'My requests', 'Holiday overview', 'My profile', 'Change password'])
})
