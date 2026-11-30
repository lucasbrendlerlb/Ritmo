import { useNavigate, useParams } from 'react-router'
import { ErrorBox } from '@/components/ErrorBox'
import { HabitForm } from '@/habits/HabitForm'
import { useHabitDetails, useUpdateHabit } from '@/habits/queries'

export function EditHabitPage() {
  const id = Number(useParams().id)
  const navigate = useNavigate()
  const details = useHabitDetails(id)
  const update = useUpdateHabit(id)

  if (details.isPending) {
    return <p className="text-muted-foreground">Carregando…</p>
  }

  if (details.isError) {
    return <ErrorBox error={details.error} />
  }

  return (
    <section className="flex flex-col gap-6">
      <div>
        <h1 className="text-2xl font-semibold">Editar hábito</h1>
        <p className="text-sm text-muted-foreground">
          Uma nova frequência passa a valer para as estatísticas de todo o histórico.
        </p>
      </div>
      <HabitForm
        habit={details.data.habit}
        submitLabel="Salvar"
        cancelTo={`/habitos/${id}`}
        pending={update.isPending}
        error={update.error}
        onSubmit={(input) => update.mutate(input, { onSuccess: () => navigate(`/habitos/${id}`) })}
      />
    </section>
  )
}
