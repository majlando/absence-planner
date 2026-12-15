// Shown for an unknown address (/xyz) or when a page fails to load.
import { isRouteErrorResponse, Link, useRouteError } from 'react-router'
import { PageTitle } from '../components/PageTitle.tsx'
import { TopBar } from '../components/TopBar.tsx'

export function ErrorPage() {
  const error = useRouteError()
  const notFound = isRouteErrorResponse(error) && error.status === 404

  return (
    <>
      <TopBar />
      <main>
        <PageTitle text={notFound ? 'Page not found' : 'Something went wrong'} />
        <h1>{notFound ? 'Page not found' : 'Something went wrong'}</h1>
        <p>
          <Link to="/">Go to the home page</Link>
        </p>
      </main>
    </>
  )
}
