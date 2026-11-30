import type { FormEvent } from 'react'
import { Link } from 'react-router'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { errorMessages } from '@/lib/api'

type AuthFormProps = {
  title: string
  description: string
  submitLabel: string
  passwordHint?: string
  passwordAutoComplete: 'current-password' | 'new-password'
  pending: boolean
  error: unknown
  onSubmit: (credentials: { email: string; password: string }) => void
  footer: { text: string; linkLabel: string; to: string }
}

/** Formulário de e-mail e senha, usado no login e no cadastro. */
export function AuthForm(props: AuthFormProps) {
  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    props.onSubmit({
      email: String(form.get('email') ?? ''),
      password: String(form.get('password') ?? ''),
    })
  }

  return (
    <main className="flex min-h-svh items-center justify-center p-4">
      <Card className="w-full max-w-sm">
        <CardHeader>
          <CardTitle className="text-xl">{props.title}</CardTitle>
          <CardDescription>{props.description}</CardDescription>
        </CardHeader>
        <CardContent>
          <form className="flex flex-col gap-4" onSubmit={handleSubmit} noValidate>
            <div className="flex flex-col gap-2">
              <Label htmlFor="email">E-mail</Label>
              <Input id="email" name="email" type="email" autoComplete="email" required autoFocus />
            </div>
            <div className="flex flex-col gap-2">
              <Label htmlFor="password">Senha</Label>
              <Input
                id="password"
                name="password"
                type="password"
                autoComplete={props.passwordAutoComplete}
                required
              />
              {props.passwordHint && <p className="text-xs text-muted-foreground">{props.passwordHint}</p>}
            </div>

            {props.error != null && (
              <ul role="alert" className="rounded-md bg-destructive/10 p-3 text-sm text-destructive">
                {errorMessages(props.error).map((message) => (
                  <li key={message}>{message}</li>
                ))}
              </ul>
            )}

            <Button type="submit" disabled={props.pending}>
              {props.pending ? 'Aguarde…' : props.submitLabel}
            </Button>

            <p className="text-center text-sm text-muted-foreground">
              {props.footer.text}{' '}
              <Link to={props.footer.to} className="font-medium text-foreground underline underline-offset-4">
                {props.footer.linkLabel}
              </Link>
            </p>
          </form>
        </CardContent>
      </Card>
    </main>
  )
}
