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

// Reads the error messages from a failed API call (a 400 answer).
export async function errorMessages(failed: unknown): Promise<string[]> {
  try {
    const problem = (await (failed as Response).json()) as HttpValidationProblemDetails
    return Object.values(problem.errors ?? {}).flat()
  } catch {
    return ['Something went wrong']
  }
}
