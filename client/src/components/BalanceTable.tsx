import type { BalanceResponse } from '../api/ApiClient.ts'
import { formatDate } from './calendar.ts'

// Shows holiday balances in hours. Used by the home page and the employee page.

export const accounts = [
  { key: 'Weeks1To5', label: 'Weeks 1–5' },
  { key: 'Week6', label: 'Week 6' },
]

export function accountLabel(account: string) {
  return accounts.find((a) => a.key === account)?.label ?? account
}

// The holiday year in words: "Sep 2025 – Aug 2026" for weeks 1–5, "2025" for week 6 (the calendar year).
export function holidayYearLabel(account: string, periodStart: string) {
  const year = Number(periodStart.slice(0, 4))
  return account === 'Week6' ? String(year) : `Sep ${year} – Aug ${year + 1}`
}

// The hours left in one account that can be used today.
export function usableNow(balances: BalanceResponse[], account: string, today: string) {
  return balances
    .filter((b) => b.account === account && b.usableFrom <= today && b.remaining > 0)
    .reduce((sum, b) => sum + b.remaining, 0)
}

// Today as yyyy-mm-dd in local time ('sv-SE' happens to use that format).
export function today() {
  return new Date().toLocaleDateString('sv-SE')
}

// True when there is holiday left that expires within 3 months. Dates are yyyy-mm-dd.
export function expiresSoon(balance: BalanceResponse, today: string) {
  const limit = new Date(today + 'T00:00:00Z')
  limit.setUTCMonth(limit.getUTCMonth() + 3)
  // Hours are kept with 4 decimals. Less than 0.005 is shown as 0.00, so it gives no warning.
  return balance.remaining >= 0.005 && balance.expires <= limit.toISOString().slice(0, 10)
}

export function BalanceTable({ balances }: { balances: BalanceResponse[] }) {
  if (balances.length === 0) return <p>No holiday earned yet</p>

  return (
    <table>
      <thead>
        <tr>
          <th>Account</th>
          <th>Holiday year</th>
          <th className="num">Earned hours</th>
          <th className="num">Used hours</th>
          <th className="num">Hours left</th>
          <th>Usable from</th>
          <th>Expires</th>
        </tr>
      </thead>
      <tbody>
        {balances.map((b) => (
          <tr key={b.account + b.periodStart}>
            <td>{accountLabel(b.account)}</td>
            <td>{holidayYearLabel(b.account, b.periodStart)}</td>
            <td className="num">{b.earned.toFixed(2)}</td>
            <td className="num">{b.used.toFixed(2)}</td>
            <td className="num">{b.remaining.toFixed(2)}</td>
            <td>{formatDate(b.usableFrom)}</td>
            <td>
              {/* e.g. "2026-12-31 (soon)": holiday left that expires within 3 months */}
              {formatDate(b.expires)} {expiresSoon(b, today()) && <strong>(soon)</strong>}
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
