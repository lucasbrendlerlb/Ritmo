import { useNavigate } from 'react-router'
import { HabitForm } from '@/habits/HabitForm'
import { useCreateHabit } from '@/habits/queries'

export function NewHabitPage() {
  const navigate = useNavigate()
  const create = useCreateHabit()

  return (
    <section className="flex flex-col gap-6">
      <h1 className="text-2xl font-semibold">Novo hábito</h1>
      <HabitForm
        submitLabel="Criar hábito"
        cancelTo="/habitos"
        pending={create.isPending}
        error={create.error}
        onSubmit={(input) => create.mutate(input, { onSuccess: () => navigate('/habitos') })}
      />
    </section>
  )
}
