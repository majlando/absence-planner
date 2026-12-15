import { Form, NavLink, Outlet, redirect, useLoaderData, useNavigation } from 'react-router'
import { api, loaderError, removeToken } from '../api/index.ts'
import type { MeResponse } from '../api/ApiClient.ts'
import { menuFor } from './menu.ts'
import { TopBar } from './TopBar.tsx'

// Runs before every page inside the layout. Not logged in? Then go to the login page.
export async function layoutLoader() {
  try {
    const response = await api.api.getApiAuthMe()
    return response.data
  } catch (failed) {
    return loaderError(failed)
  }
}

// Logging out = forgetting the token.
export function logoutAction() {
  removeToken()
  return redirect('/login')
}

export function Layout() {
  const me = useLoaderData() as MeResponse
  // True while the next page is loading, e.g. on a slow connection.
  const loading = useNavigation().state === 'loading'

  return (
    <>
      {loading && <div className="loading" role="progressbar" aria-label="Loading" />}
      <TopBar>
        <nav>
          {menuFor(me.role).map((item) => (
            // Only the "active" class: by default NavLink also adds "pending" while the page loads,
            // and .pending is our striped pending-holiday style.
            <NavLink key={item.to} to={item.to} end className={({ isActive }) => (isActive ? 'active' : undefined)}>
              {item.label}
            </NavLink>
          ))}
        </nav>
        <div className="user">
          <span>{me.email}</span>
          <Form method="post" action="/logout">
            <button type="submit" className="logout">
              Log out
            </button>
          </Form>
        </div>
      </TopBar>
      <main>
        <Outlet />
      </main>
    </>
  )
}
