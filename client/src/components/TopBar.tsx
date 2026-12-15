import type { ReactNode } from 'react'

// The navy bar at the top of every page: the app name on the left, then what the page puts in it (menu, Log out).
export function TopBar({ children }: { children?: ReactNode }) {
  return (
    <header className="topbar">
      <div className="topbar-inner">
        <strong className="brand">
          <img src="/favicon.svg" alt="" width="24" height="24" />
          <span>Absence Planner</span>
        </strong>
        {children}
      </div>
    </header>
  )
}
