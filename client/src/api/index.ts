// The API client and helpers that all pages share.
// ApiClient.ts is generated from the API's Swagger: run `npm run gen:api` while the API runs.
import { redirect } from 'react-router'
import { Api, type HttpValidationProblemDetails } from './ApiClient.ts'

// The login token (JWT). sessionStorage forgets it when the tab is closed.
export function saveToken(token: string) {
  sessionStorage.setItem('token', token)
}

export function removeToken() {
  sessionStorage.removeItem('token')
}

// Same-origin: nginx (Docker) and the Vite dev server proxy /api to the API.
// Every call sends the token as "Authorization: Bearer <token>".
export const api = new Api({
  baseUrl: '',
  securityWorker: () => {
    const token = sessionStorage.getItem('token')
    return token ? { headers: { Authorization: `Bearer ${token}` } } : {}
  },
})

// What happens when a page fails to load: not logged in (401) redirects to the login page,
// the wrong role (403) to the home page. Anything else (e.g. the server is down) shows the error page.
export function loaderError(failed: unknown) {
  if (failed instanceof Response && failed.status === 401) return redirect('/login')
  if (failed instanceof Response && failed.status === 403) return redirect('/')
  throw failed
}

// Reads the error messages from a failed API call (a 400 response).
export async function errorMessages(failed: unknown): Promise<string[]> {
  if (failed instanceof Response && failed.status === 401) return ['You are logged out. Log in again.']
  try {
    const problem = (await (failed as Response).json()) as HttpValidationProblemDetails
    return Object.values(problem.errors ?? {}).flat()
  } catch {
    return ['Something went wrong']
  }
}
