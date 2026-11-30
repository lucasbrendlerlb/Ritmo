import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import type { Habit, HabitDetails, HabitInput } from '@/lib/types'

// Chaves em hierarquia: invalidar ['habits'] recarrega listas e detalhes de uma vez.
export const habitKeys = {
  all: ['habits'] as const,
  list: (archived: boolean) => ['habits', 'list', archived] as const,
  detail: (id: number) => ['habits', 'detail', id] as const,
}

export function useHabits(archived: boolean) {
  return useQuery({
    queryKey: habitKeys.list(archived),
    queryFn: () => api<Habit[]>(`/api/habits${archived ? '?archived=true' : ''}`),
  })
}

export function useHabitDetails(id: number) {
  return useQuery({
    queryKey: habitKeys.detail(id),
    queryFn: () => api<HabitDetails>(`/api/habits/${id}`),
  })
}

/** Depois de qualquer mudança em hábitos, recarrega as listas, os detalhes e a agenda. */
function useInvalidateHabits() {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: habitKeys.all }),
      queryClient.invalidateQueries({ queryKey: ['agenda'] }),
    ])
}

export function useCreateHabit() {
  const invalidate = useInvalidateHabits()
  return useMutation({
    mutationFn: (input: HabitInput) => api<Habit>('/api/habits', { method: 'POST', body: input }),
    onSuccess: invalidate,
  })
}

export function useUpdateHabit(id: number) {
  const invalidate = useInvalidateHabits()
  return useMutation({
    mutationFn: (input: HabitInput) => api<void>(`/api/habits/${id}`, { method: 'PUT', body: input }),
    onSuccess: invalidate,
  })
}

export function useSetArchived(id: number) {
  const invalidate = useInvalidateHabits()
  return useMutation({
    mutationFn: (archived: boolean) =>
      api<void>(`/api/habits/${id}/${archived ? 'archive' : 'unarchive'}`, { method: 'POST' }),
    onSuccess: invalidate,
  })
}
