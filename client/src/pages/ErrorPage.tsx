import { isRouteErrorResponse, Link, useRouteError } from 'react-router'
import { PageTitle } from '../components/PageTitle.tsx'

// Shown for an unknown address, or when a page fails.
export function ErrorPage() {
  const error = useRouteError()
  const notFound = isRouteErrorResponse(error) && error.status === 404

  return (
    <main>
      <header>
        <strong className="brand">
          <img src="/favicon.svg" alt="" width="24" height="24" />
          Absence Planner
        </strong>
      </header>
      <PageTitle text={notFound ? 'Page not found' : 'Something went wrong'} />
      <h1>{notFound ? 'Page not found' : 'Something went wrong'}</h1>
      <p>
        <Link to="/">Go to the home page</Link>
      </p>
    </main>
  )
}
