import { useState } from 'react'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router'
import { ErrorBox } from '@/components/ErrorBox'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import { api } from '@/lib/api'
import { addDays, formatDay, formatLong, formatWeekday } from '@/lib/dates'
import { habitColorClasses } from '@/lib/habitColors'
import type { Agenda } from '@/lib/types'
import { cn } from '@/lib/utils'

/** Quantos dias para trás dá para registrar (mesma regra da API). */
const BACKFILL_DAYS = 7

const agendaKey = (date: string | null) => ['agenda', date ?? 'today'] as const

export function TodayPage() {
  // null = hoje (quem sabe que dia é hoje em Brasília é a API).
  const [selectedDate, setSelectedDate] = useState<string | null>(null)
  const [showPicker, setShowPicker] = useState(false)

  const queryKey = agendaKey(selectedDate)
  const agenda = useQuery({
    queryKey,
    queryFn: () => api<Agenda>(selectedDate ? `/api/agenda?date=${selectedDate}` : '/api/agenda'),
    placeholderData: keepPreviousData, // ao trocar de dia, mantém a tela anterior até a nova chegar
  })
  const toggle = useToggleCheckIn(queryKey)

  if (agenda.isPending) {
    return <p className="text-muted-foreground">Carregando…</p>
  }

  if (agenda.isError) {
    return <ErrorBox error={agenda.error} />
  }

  const { date, today, habits } = agenda.data
  const isToday = date === today
  const pickerDays = Array.from({ length: BACKFILL_DAYS + 1 }, (_, i) => addDays(today, i - BACKFILL_DAYS))

  return (
    <section className="flex flex-col gap-4">
      <header className="flex flex-wrap items-end justify-between gap-2">
        <div>
          <h1 className="text-2xl font-semibold">{isToday ? 'Hoje' : 'Registrar dia anterior'}</h1>
          <p className="text-sm text-muted-foreground first-letter:uppercase">{formatLong(date)}</p>
        </div>
        <Button variant="link" className="px-0" onClick={() => setShowPicker((show) => !show)}>
          {showPicker ? 'Fechar' : 'Registrar dias anteriores'}
        </Button>
      </header>

      {showPicker && (
        <div className="flex gap-1 overflow-x-auto" role="group" aria-label="Escolha o dia">
          {pickerDays.map((day) => (
            <button
              key={day}
              type="button"
              onClick={() => setSelectedDate(day === today ? null : day)}
              aria-pressed={day === date}
              aria-label={formatLong(day)}
              className={cn(
                'flex min-w-11 flex-col items-center rounded-lg border px-2 py-1 text-xs',
                day === date ? 'border-primary bg-primary text-primary-foreground' : 'hover:bg-muted',
              )}
            >
              <span>{day === today ? 'hoje' : formatWeekday(day)}</span>
              <span className="text-base font-medium">{formatDay(day)}</span>
            </button>
          ))}
        </div>
      )}

      {toggle.isError && <ErrorBox error={toggle.error} />}

      {habits.length === 0 ? (
        <div className="rounded-lg border border-dashed p-6 text-center text-muted-foreground">
          <p>Nenhum hábito previsto para este dia.</p>
          {isToday && (
            <Link to="/habitos/novo" className="mt-2 inline-block text-sm text-foreground underline underline-offset-4">
              Criar um hábito
            </Link>
          )}
        </div>
      ) : (
        <ul className="flex flex-col divide-y rounded-lg border">
          {habits.map((habit) => (
            <li key={habit.id}>
              <label className="flex cursor-pointer items-center gap-3 p-3 hover:bg-muted/50">
                <Checkbox
                  checked={habit.done}
                  onCheckedChange={(checked) => toggle.mutate({ habitId: habit.id, date, done: checked === true })}
                />
                <span className={cn('size-3 shrink-0 rounded-full', habitColorClasses[habit.color])} aria-hidden />
                <span className={cn('flex-1', habit.done && 'text-muted-foreground line-through')}>{habit.name}</span>
                {habit.weekProgress && (
                  <span className="text-xs text-muted-foreground">
                    {habit.weekProgress.done} de {habit.weekProgress.target} nesta semana
                  </span>
                )}
              </label>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

type ToggleVariables = { habitId: number; date: string; done: boolean }

/** Marca ou desmarca um hábito, atualizando a tela antes da resposta (e desfazendo se a API recusar). */
function useToggleCheckIn(queryKey: ReturnType<typeof agendaKey>) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ habitId, date, done }: ToggleVariables) =>
      api<void>(`/api/habits/${habitId}/check-ins/${date}`, { method: done ? 'PUT' : 'DELETE' }),

    onMutate: async ({ habitId, done }) => {
      await queryClient.cancelQueries({ queryKey })
      const previous = queryClient.getQueryData<Agenda>(queryKey)

      queryClient.setQueryData<Agenda>(queryKey, (agenda) =>
        agenda && {
          ...agenda,
          habits: agenda.habits.map((habit) =>
            habit.id !== habitId
              ? habit
              : {
                  ...habit,
                  done,
                  weekProgress: habit.weekProgress && {
                    ...habit.weekProgress,
                    done: habit.weekProgress.done + (done ? 1 : -1),
                  },
                },
          ),
        },
      )

      return { previous }
    },

    onError: (_error, _variables, result) => {
      if (result?.previous) {
        queryClient.setQueryData(queryKey, result.previous)
      }
    },

    onSettled: () => {
      // Recarrega o que depende dos check-ins (agenda de outros dias, sequências etc.).
      void queryClient.invalidateQueries({ queryKey: ['agenda'] })
      void queryClient.invalidateQueries({ queryKey: ['habits'] })
    },
  })
}
