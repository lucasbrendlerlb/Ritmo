import { NavLink, Outlet } from 'react-router'
import { useLogout } from '@/auth/auth'
import { Button } from '@/components/ui/button'
import type { User } from '@/lib/types'
import { cn } from '@/lib/utils'

const navLinkClass = ({ isActive }: { isActive: boolean }) =>
  cn(isActive ? 'font-medium text-foreground' : 'text-muted-foreground hover:text-foreground')

export function AppLayout({ user }: { user: User }) {
  const logout = useLogout()

  return (
    <div className="min-h-svh">
      <header className="border-b">
        <div className="mx-auto flex max-w-2xl items-center gap-4 px-4 py-3">
          <span className="font-semibold">Ritmo</span>
          <nav className="flex gap-3 text-sm">
            <NavLink to="/" end className={navLinkClass}>
              Hoje
            </NavLink>
            <NavLink to="/habitos" className={navLinkClass}>
              Meus hábitos
            </NavLink>
          </nav>
          <div className="ml-auto flex items-center gap-3 text-sm">
            <span className="hidden text-muted-foreground sm:inline">{user.email}</span>
            <Button variant="outline" size="sm" onClick={() => logout.mutate()} disabled={logout.isPending}>
              Sair
            </Button>
          </div>
        </div>
      </header>
      <main className="mx-auto max-w-2xl p-4">
        <Outlet />
      </main>
    </div>
  )
}
