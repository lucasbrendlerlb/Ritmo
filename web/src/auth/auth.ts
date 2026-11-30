import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import { api, ApiError } from '@/lib/api'
import type { User } from '@/lib/types'

export const currentUserKey = ['me'] as const

type Credentials = { email: string; password: string }

/**
 * Quem está logado. O cookie é HttpOnly, então o JavaScript não consegue lê-lo:
 * a única forma de saber é perguntar à API. 401 significa "ninguém logado" (null).
 */
export function useCurrentUser() {
  return useQuery({
    queryKey: currentUserKey,
    queryFn: async () => {
      try {
        return await api<User>('/api/auth/me')
      } catch (error) {
        if (error instanceof ApiError && error.status === 401) {
          return null
        }
        throw error
      }
    },
    staleTime: Infinity,
    retry: false,
  })
}

function useSignIn(path: string) {
  const queryClient = useQueryClient()
  const navigate = useNavigate()

  return useMutation({
    mutationFn: (credentials: Credentials) => api<User>(path, { method: 'POST', body: credentials }),
    onSuccess: (user) => {
      queryClient.setQueryData(currentUserKey, user)
      navigate('/', { replace: true })
    },
  })
}

export const useLogin = () => useSignIn('/api/auth/login')

export const useRegister = () => useSignIn('/api/auth/register')

export function useLogout() {
  const queryClient = useQueryClient()
  const navigate = useNavigate()

  return useMutation({
    mutationFn: () => api<void>('/api/auth/logout', { method: 'POST' }),
    onSuccess: () => {
      queryClient.clear() // apaga do cache os dados da pessoa que saiu
      queryClient.setQueryData(currentUserKey, null)
      navigate('/entrar', { replace: true })
    },
  })
}
