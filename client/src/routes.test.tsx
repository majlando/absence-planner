// Tests the login flow and error handling in the browser (with a mocked API).
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { afterEach, expect, test, vi } from 'vitest'
import { routes } from './routes.tsx'

// Makes every API call return this status, e.g. 401 (not logged in / wrong password).
function apiAnswers(status: number) {
  vi.spyOn(globalThis, 'fetch').mockResolvedValue(new Response(null, { status }))
}

// Opens the login page and logs in with a wrong password.
function logIn() {
  render(<RouterProvider router={createMemoryRouter(routes, { initialEntries: ['/login'] })} />)
  fireEvent.change(screen.getByLabelText('Email'), { target: { value: 'anne@businessesbjerg.com' } })
  fireEvent.change(screen.getByLabelText('Password'), { target: { value: 'wrong' } })
  fireEvent.click(screen.getByRole('button', { name: 'Log in' }))
}

afterEach(() => {
  cleanup()
  vi.restoreAllMocks()
})

test('not logged in is sent to the login page', async () => {
  // Arrange
  apiAnswers(401)

  // Act
  render(<RouterProvider router={createMemoryRouter(routes)} />)

  // Assert
  expect(await screen.findByRole('heading', { name: 'Log in' })).toBeDefined()
  expect(document.title).toBe('Log in | Absence Planner')
})

test('a server error shows the error page, not the login page', async () => {
  // Arrange
  apiAnswers(500)

  // Act
  render(<RouterProvider router={createMemoryRouter(routes)} />)

  // Assert
  expect(await screen.findByRole('heading', { name: 'Something went wrong' })).toBeDefined()
  expect(document.title).toBe('Something went wrong | Absence Planner')
})

test('wrong password shows an error', async () => {
  // Arrange
  apiAnswers(401)

  // Act
  logIn()

  // Assert
  expect((await screen.findByRole('alert')).textContent).toBe('Wrong email or password')
})
