import { AuthForm } from '@/auth/AuthForm'
import { useRegister } from '@/auth/auth'

export function RegisterPage() {
  const register = useRegister()

  return (
    <AuthForm
      title="Criar conta"
      description="Só precisa de e-mail e senha."
      submitLabel="Criar conta"
      passwordHint="Pelo menos 8 caracteres."
      passwordAutoComplete="new-password"
      pending={register.isPending}
      error={register.error}
      onSubmit={(credentials) => register.mutate(credentials)}
      footer={{ text: 'Já tem conta?', linkLabel: 'Entrar', to: '/entrar' }}
    />
  )
}
