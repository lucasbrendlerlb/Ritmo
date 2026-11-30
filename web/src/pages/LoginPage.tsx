import { AuthForm } from '@/auth/AuthForm'
import { useLogin } from '@/auth/auth'

export function LoginPage() {
  const login = useLogin()

  return (
    <AuthForm
      title="Entrar no Ritmo"
      description="Acompanhe seus hábitos, um dia de cada vez."
      submitLabel="Entrar"
      passwordAutoComplete="current-password"
      pending={login.isPending}
      error={login.error}
      onSubmit={(credentials) => login.mutate(credentials)}
      footer={{ text: 'Ainda não tem conta?', linkLabel: 'Criar conta', to: '/cadastro' }}
    />
  )
}
