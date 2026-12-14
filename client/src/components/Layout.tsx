import { Form, NavLink, Outlet, redirect, useLoaderData, useNavigation } from 'react-router'
import { api, loaderError, removeToken } from '../api/index.ts'
import type { MeResponse } from '../api/ApiClient.ts'
import { menuFor } from './menu.ts'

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
      <header>
        <strong className="brand">
          <img src="/favicon.svg" alt="" width="24" height="24" />
          Absence Planner
        </strong>
        <span>{me.email}</span>
        <Form method="post" action="/logout">
          <button type="submit" className="secondary">
            Log out
          </button>
        </Form>
      </header>
      <nav>
        {menuFor(me.role).map((item) => (
          <NavLink key={item.to} to={item.to} end>
            {item.label}
          </NavLink>
        ))}
      </nav>
      <main>
        <Outlet />
      </main>
      {/* A navy band at the bottom, like on businessesbjerg.com */}
      <footer>
        <p>
          Absence Planner for <a href="https://www.businessesbjerg.com/">Business Esbjerg</a>
        </p>
      </footer>
    </>
  )
}
