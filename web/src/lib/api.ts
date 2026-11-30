/**
 * Cliente da API. As URLs são relativas ("/api/..."): em desenvolvimento o Vite repassa para a API,
 * e em produção o React e a API estão no mesmo endereço. Assim o cookie de login vai junto sozinho.
 */

/** Erro devolvido pela API, a partir do ProblemDetails. */
export class ApiError extends Error {
  readonly status: number
  readonly details: string[]

  constructor(status: number, message: string, details: string[] = []) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.details = details
  }
}

type RequestOptions = {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
}

export async function api<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const hasBody = options.body !== undefined
  const response = await fetch(path, {
    method: options.method ?? 'GET',
    headers: hasBody ? { 'Content-Type': 'application/json' } : undefined,
    body: hasBody ? JSON.stringify(options.body) : undefined,
  })

  if (!response.ok) {
    throw await toApiError(response)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

type ProblemDetails = {
  title?: string
  errors?: Record<string, string[]>
}

async function toApiError(response: Response): Promise<ApiError> {
  const fallback =
    response.status >= 500
      ? 'O servidor encontrou um erro. Tente de novo em instantes.'
      : 'Não foi possível completar a operação.'

  try {
    const problem = (await response.json()) as ProblemDetails
    const details = problem.errors ? Object.values(problem.errors).flat() : []
    return new ApiError(response.status, problem.title ?? fallback, details)
  } catch {
    // Resposta sem corpo JSON (por exemplo, a API fora do ar atrás do proxy).
    return new ApiError(response.status, fallback)
  }
}

/** Mensagens para mostrar ao usuário a partir de um erro qualquer. */
export function errorMessages(error: unknown): string[] {
  if (error instanceof ApiError) {
    return error.details.length > 0 ? error.details : [error.message]
  }

  return ['Não foi possível falar com o servidor. Verifique sua conexão.']
}
