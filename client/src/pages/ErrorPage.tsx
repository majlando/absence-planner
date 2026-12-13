import { isRouteErrorResponse, Link, useRouteError } from 'react-router'

// Shown for an unknown address, or when a page fails.
export function ErrorPage() {
  const error = useRouteError()
  const notFound = isRouteErrorResponse(error) && error.status === 404

  return (
    <main>
      <header>
        <strong>Absence Planner · Business Esbjerg</strong>
      </header>
      <h1>{notFound ? 'Page not found' : 'Something went wrong'}</h1>
      <p>
        <Link to="/">Go to the home page</Link>
      </p>
    </main>
  )
}
