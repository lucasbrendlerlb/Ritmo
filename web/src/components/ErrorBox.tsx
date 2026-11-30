import { errorMessages } from '@/lib/api'

/** Caixa de erro com as mensagens da API (ou de rede). */
export function ErrorBox({ error }: { error: unknown }) {
  return (
    <ul role="alert" className="rounded-md bg-destructive/10 p-3 text-sm text-destructive">
      {errorMessages(error).map((message) => (
        <li key={message}>{message}</li>
      ))}
    </ul>
  )
}
