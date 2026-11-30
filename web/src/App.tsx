import { Navigate, Outlet, Route, Routes } from 'react-router'
import { useCurrentUser } from '@/auth/auth'
import { AppLayout } from '@/components/AppLayout'
import { errorMessages } from '@/lib/api'
import { EditHabitPage } from '@/pages/EditHabitPage'
import { HabitDetailsPage } from '@/pages/HabitDetailsPage'
import { HabitsPage } from '@/pages/HabitsPage'
import { LoginPage } from '@/pages/LoginPage'
import { NewHabitPage } from '@/pages/NewHabitPage'
import { RegisterPage } from '@/pages/RegisterPage'
import { TodayPage } from '@/pages/TodayPage'

export function App() {
  return (
    <Routes>
      <Route element={<GuestOnly />}>
        <Route path="/entrar" element={<LoginPage />} />
        <Route path="/cadastro" element={<RegisterPage />} />
      </Route>
      <Route element={<RequireAuth />}>
        <Route index element={<TodayPage />} />
        <Route path="/habitos" element={<HabitsPage />} />
        <Route path="/habitos/novo" element={<NewHabitPage />} />
        <Route path="/habitos/:id" element={<HabitDetailsPage />} />
        <Route path="/habitos/:id/editar" element={<EditHabitPage />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

/** Telas do app: sem login, vai para /entrar. */
function RequireAuth() {
  const user = useCurrentUser()

  if (user.isPending) {
    return <FullPageMessage>Carregando…</FullPageMessage>
  }

  if (user.isError) {
    return <FullPageMessage>{errorMessages(user.error)[0]}</FullPageMessage>
  }

  if (!user.data) {
    return <Navigate to="/entrar" replace />
  }

  return <AppLayout user={user.data} />
}

/** Login e cadastro: quem já está logado vai direto para o app. */
function GuestOnly() {
  const user = useCurrentUser()

  if (user.isPending) {
    return <FullPageMessage>Carregando…</FullPageMessage>
  }

  if (user.data) {
    return <Navigate to="/" replace />
  }

  return <Outlet />
}

function FullPageMessage({ children }: { children: React.ReactNode }) {
  return <div className="flex min-h-svh items-center justify-center p-4 text-muted-foreground">{children}</div>
}
