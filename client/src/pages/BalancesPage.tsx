// Everyone's holiday balances, one row per account and holiday year. For accounting and admins.
import { Link, useLoaderData } from 'react-router'
import { api, loaderError } from '../api/index.ts'
import type { EmployeeBalancesResponse } from '../api/ApiClient.ts'
import { accountLabel, expiresSoon, holidayYearLabel } from '../components/BalanceTable.tsx'
import { formatDate, today } from '../components/calendar.ts'
import { PageTitle } from '../components/PageTitle.tsx'

// Only accounting and admins may see this page. Others are sent to the home page.
export async function balancesLoader() {
  try {
    // getApiBalances2 is GET /api/balances (everyone). The generator picks the name.
    const response = await api.api.getApiBalances2()
    return response.data
  } catch (failed) {
    return loaderError(failed)
  }
}

export function BalancesPage() {
  const employees = useLoaderData() as EmployeeBalancesResponse[]

  return (
    <>
      <PageTitle text="Balances" />
      <h1>Balances</h1>
      <div className="scroll">
        <table>
          <thead>
            <tr>
              <th>Name</th>
              <th>Account</th>
              <th>Holiday year</th>
              <th className="num">Hours left</th>
              <th>Expires</th>
            </tr>
          </thead>
          <tbody>
            {employees.map((employee) =>
              employee.balances.length === 0 ? (
                <tr key={employee.userId}>
                  <td>
                    <Link to={`/employees/${employee.userId}`}>{employee.name}</Link>
                  </td>
                  <td colSpan={4}>No holiday earned yet</td>
                </tr>
              ) : (
                employee.balances.map((b) => (
                  <tr key={employee.userId + b.account + b.periodStart}>
                    <td>
                      <Link to={`/employees/${employee.userId}`}>{employee.name}</Link>
                    </td>
                    <td>{accountLabel(b.account)}</td>
                    <td>{holidayYearLabel(b.account, b.periodStart)}</td>
                    <td className="num">{b.remaining.toFixed(2)}</td>
                    <td>
                      {/* e.g. "31-12-2026 (soon)": holiday left that expires within 3 months */}
                      {formatDate(b.expires)} {expiresSoon(b, today()) && <strong>(soon)</strong>}
                    </td>
                  </tr>
                ))
              ),
            )}
          </tbody>
        </table>
      </div>
    </>
  )
}
