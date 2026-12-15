// The login page: email and password. On success the token is saved and the user goes to the home page.
import { Form, redirect, useActionData, useNavigation, type ActionFunctionArgs } from 'react-router'
import { api, saveToken } from '../api/index.ts'
import { PageTitle } from '../components/PageTitle.tsx'
import { TopBar } from '../components/TopBar.tsx'

// Runs when the form is submitted.
export async function loginAction({ request }: ActionFunctionArgs) {
  const form = await request.formData()
  try {
    const response = await api.api.postApiAuthLogin({
      email: String(form.get('email')),
      password: String(form.get('password')),
    })
    saveToken(response.data.token)
  } catch (failed) {
    const status = failed instanceof Response ? failed.status : 0
    if (status === 401) return { error: 'Wrong email or password' }
    // 429: too many wrong passwords in a row (the API's LoginLimit).
    if (status === 429) return { error: 'Too many wrong passwords. Try again in 15 minutes.' }
    return { error: 'Something went wrong' }
  }
  return redirect('/')
}

export function LoginPage() {
  const result = useActionData() as { error: string } | undefined
  // True while submitting: the button is disabled, so a double-click doesn't submit twice.
  const busy = useNavigation().state === 'submitting'

  return (
    <>
      <TopBar />
      <main>
        <PageTitle text="Log in" />
        <h1>Log in</h1>
        {result && <p role="alert">{result.error}</p>}
        <Form method="post">
          <label>
            Email <input name="email" type="email" required />
          </label>
          <label>
            Password <input name="password" type="password" required />
          </label>
          <button type="submit" disabled={busy}>
            {busy ? 'Logging in…' : 'Log in'}
          </button>
        </Form>
      </main>
    </>
  )
}
