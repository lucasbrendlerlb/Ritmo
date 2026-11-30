import { useState } from 'react'
import { Link } from 'react-router'
import { ChoiceButton } from '@/components/ChoiceButton'
import { ErrorBox } from '@/components/ErrorBox'
import { Button } from '@/components/ui/button'
import { useHabits } from '@/habits/queries'
import { habitColorClasses } from '@/lib/habitColors'
import { describeFrequency, formatStreak } from '@/lib/habits'
import { cn } from '@/lib/utils'

export function HabitsPage() {
  const [archived, setArchived] = useState(false)
  const habits = useHabits(archived)

  return (
    <section className="flex flex-col gap-4">
      <header className="flex items-center justify-between gap-2">
        <h1 className="text-2xl font-semibold">Meus hábitos</h1>
        <Button asChild>
          <Link to="/habitos/novo">Novo hábito</Link>
        </Button>
      </header>

      <div className="flex gap-1" role="group" aria-label="Filtro">
        <ChoiceButton selected={!archived} onClick={() => setArchived(false)}>
          Ativos
        </ChoiceButton>
        <ChoiceButton selected={archived} onClick={() => setArchived(true)}>
          Arquivados
        </ChoiceButton>
      </div>

      {habits.isPending && <p className="text-muted-foreground">Carregando…</p>}
      {habits.isError && <ErrorBox error={habits.error} />}

      {habits.data?.length === 0 && (
        <p className="rounded-lg border border-dashed p-6 text-center text-muted-foreground">
          {archived ? 'Nenhum hábito arquivado.' : 'Você ainda não tem hábitos. Que tal criar o primeiro?'}
        </p>
      )}

      {habits.data && habits.data.length > 0 && (
        <ul className="flex flex-col divide-y rounded-lg border">
          {habits.data.map((habit) => (
            <li key={habit.id}>
              <Link to={`/habitos/${habit.id}`} className="flex items-center gap-3 p-3 hover:bg-muted/50">
                <span className={cn('size-3 shrink-0 rounded-full', habitColorClasses[habit.color])} aria-hidden />
                <span className="flex flex-1 flex-col">
                  <span className="font-medium">{habit.name}</span>
                  <span className="text-xs text-muted-foreground">{describeFrequency(habit)}</span>
                </span>
                {!archived && (
                  <span className="text-right text-sm">
                    <span className="block font-medium">{formatStreak(habit, habit.currentStreak)}</span>
                    <span className="block text-xs text-muted-foreground">sequência atual</span>
                  </span>
                )}
              </Link>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
