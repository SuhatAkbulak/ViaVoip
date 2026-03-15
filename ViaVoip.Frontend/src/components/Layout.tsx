import { Outlet, Link, useLocation } from 'react-router-dom'
import { PhoneCall, PhoneForwarded, Settings, Home, Database, ChevronDown } from 'lucide-react'
import { useAuth } from '../auth/AuthContext'
import { Button } from './ui'

type NavItem =
  | { to: string; label: string; icon: typeof Home }
  | { label: string; icon: typeof PhoneCall; children: { to: string; label: string }[] }

const nav: NavItem[] = [
  { to: '/', label: 'Home', icon: Home },
  {
    label: 'Calls',
    icon: PhoneCall,
    children: [
      { to: '/calls', label: 'All Calls' },
      { to: '/calls/masked', label: 'Masked Call' },
      { to: '/calls/direct-planner', label: 'Direct Planner' },
    ],
  },
  { to: '/routing', label: 'Calls to Route', icon: PhoneForwarded },
  { to: '/project-settings', label: 'Project Settings', icon: Settings },
  { to: '/weaviatedbs', label: 'Vector Dbs', icon: Database },
]

export default function Layout() {
  const { username, logout } = useAuth()
  const location = useLocation()

  return (
    <div className="min-h-screen flex bg-vg-bg">
      <aside className="w-56 bg-vg-surface border-r border-vg-border flex flex-col">
        <div className="p-4 border-b border-vg-border">
          <span className="font-semibold text-vg-fg">ViaVoip</span>
        </div>
        <nav className="p-2 flex-1">
          {nav.map((item) => {
            if ('children' in item) {
              const isCallsActive = item.children.some(c => c.to === location.pathname)
              return (
                <div key={item.label} className="mb-1">
                  <div
                    className={`flex items-center gap-3 px-3 py-2 rounded-vg text-sm ${
                      isCallsActive ? 'text-vg-accent font-medium' : 'text-vg-muted'
                    }`}
                  >
                    <item.icon className="shrink-0 size-4" aria-hidden />
                    {item.label}
                    <ChevronDown className={`size-3.5 ml-auto shrink-0 transition-transform ${isCallsActive ? 'rotate-0' : ''}`} aria-hidden />
                  </div>
                  <div className="ml-4 mt-0.5 space-y-0.5 border-l border-vg-border pl-2">
                    {item.children.map((child) => (
                      <Link
                        key={child.to}
                        to={child.to}
                        className={`block py-1.5 px-2 rounded-vg text-sm transition-colors ${
                          location.pathname === child.to
                            ? 'bg-vg-accent/10 text-vg-accent'
                            : 'text-vg-muted hover:bg-vg-border/50 hover:text-vg-fg'
                        }`}
                      >
                        {child.label}
                      </Link>
                    ))}
                  </div>
                </div>
              )
            }
            const { to, label, icon: Icon } = item
            return (
              <Link
                key={to}
                to={to}
                className={`flex items-center gap-3 px-3 py-2 rounded-vg text-sm transition-colors ${
                  location.pathname === to
                    ? 'bg-vg-accent/10 text-vg-accent'
                    : 'text-vg-muted hover:bg-vg-border/50 hover:text-vg-fg'
                }`}
              >
                <Icon className="shrink-0 size-4" aria-hidden />
                {label}
              </Link>
            )
          })}
        </nav>
        <div className="p-3 border-t border-vg-border flex items-center justify-between gap-2">
          <span className="text-vg-muted text-sm truncate">{username}</span>
          <Button variant="ghost" type="button" onClick={logout} className="text-sm py-1">
            Log out
          </Button>
        </div>
      </aside>
      <main className="flex-1 overflow-auto p-6 text-vg-fg">
        <Outlet />
      </main>
    </div>
  )
}
