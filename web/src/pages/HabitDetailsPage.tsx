import { Link, useParams } from 'react-router'
import { ErrorBox } from '@/components/ErrorBox'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Heatmap } from '@/habits/Heatmap'
import { useHabitDetails, useSetArchived } from '@/habits/queries'
import { formatDate } from '@/lib/dates'
import { habitColorClasses } from '@/lib/habitColors'
import { describeFrequency, formatRate, formatStreak } from '@/lib/habits'
import { cn } from '@/lib/utils'

export function HabitDetailsPage() {
  const id = Number(useParams().id)
  const details = useHabitDetails(id)
  const setArchived = useSetArchived(id)

  if (details.isPending) {
    return <p className="text-muted-foreground">Carregando…</p>
  }

  if (details.isError) {
    return (
      <div className="flex flex-col gap-4">
        <ErrorBox error={details.error} />
        <Link to="/habitos" className="text-sm underline underline-offset-4">
          Voltar para Meus hábitos
        </Link>
      </div>
    )
  }

  const { habit, today, checkIns, longestStreak, completionRate30, completionRate90 } = details.data

  return (
    <section className="flex flex-col gap-6">
      <Link to="/habitos" className="text-sm text-muted-foreground hover:text-foreground">
        ← Meus hábitos
      </Link>

      <header className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex items-start gap-3">
          <span className={cn('mt-2 size-4 shrink-0 rounded-full', habitColorClasses[habit.color])} aria-hidden />
          <div>
            <h1 className="flex items-center gap-2 text-2xl font-semibold">
              {habit.name}
              {habit.isArchived && <Badge variant="secondary">Arquivado</Badge>}
            </h1>
            <p className="text-sm text-muted-foreground">
              {describeFrequency(habit)} · desde {formatDate(habit.createdOn)}
            </p>
            {habit.description && <p className="mt-2 text-sm whitespace-pre-line">{habit.description}</p>}
          </div>
        </div>

        <div className="flex gap-2">
          <Button variant="outline" size="sm" asChild>
            <Link to={`/habitos/${habit.id}/editar`}>Editar</Link>
          </Button>
          <Button
            variant="outline"
            size="sm"
            disabled={setArchived.isPending}
            onClick={() => setArchived.mutate(!habit.isArchived)}
          >
            {habit.isArchived ? 'Reativar' : 'Arquivar'}
          </Button>
        </div>
      </header>

      {setArchived.isError && <ErrorBox error={setArchived.error} />}

      <dl className="grid grid-cols-2 gap-3 sm:grid-cols-4">
        <Stat label="Sequência atual" value={formatStreak(habit, habit.currentStreak)} />
        <Stat label="Maior sequência" value={formatStreak(habit, longestStreak)} />
        <Stat label="Conclusão em 30 dias" value={formatRate(completionRate30)} />
        <Stat label="Conclusão em 90 dias" value={formatRate(completionRate90)} />
      </dl>

      <Card>
        <CardHeader>
          <CardTitle>Últimos 12 meses</CardTitle>
        </CardHeader>
        <CardContent>
          <Heatmap habit={habit} today={today} checkIns={checkIns} />
        </CardContent>
      </Card>
    </section>
  )
}

function Stat({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-lg border p-3">
      <dt className="text-xs text-muted-foreground">{label}</dt>
      <dd className="text-xl font-semibold">{value}</dd>
    </div>
  )
}
