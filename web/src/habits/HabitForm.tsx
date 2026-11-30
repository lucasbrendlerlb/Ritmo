import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { ChoiceButton } from '@/components/ChoiceButton'
import { ErrorBox } from '@/components/ErrorBox'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Textarea } from '@/components/ui/textarea'
import { habitColorClasses } from '@/lib/habitColors'
import { colorOptions, frequencyOptions, MAX_TIMES_PER_WEEK, weekDays } from '@/lib/habits'
import type { Habit, HabitColor, HabitInput, FrequencyType, WeekDay } from '@/lib/types'
import { cn } from '@/lib/utils'

type FormValues = {
  name: string
  description: string
  color: HabitColor
  frequencyType: FrequencyType
  weekDays: WeekDay[]
  timesPerWeek: number
}

const newHabitValues: FormValues = {
  name: '',
  description: '',
  color: 'green',
  frequencyType: 'daily',
  weekDays: ['monday', 'wednesday', 'friday'],
  timesPerWeek: 3,
}

function valuesFrom(habit: Habit): FormValues {
  return {
    name: habit.name,
    description: habit.description ?? '',
    color: habit.color,
    frequencyType: habit.frequencyType,
    weekDays: habit.weekDays.length > 0 ? habit.weekDays : newHabitValues.weekDays,
    timesPerWeek: habit.timesPerWeek ?? newHabitValues.timesPerWeek,
  }
}

// Só manda o campo que vale para a frequência escolhida (a API ignora os outros, mas assim fica claro).
function toInput(values: FormValues): HabitInput {
  return {
    name: values.name,
    description: values.description.trim() === '' ? null : values.description,
    color: values.color,
    frequencyType: values.frequencyType,
    weekDays: values.frequencyType === 'weekDays' ? values.weekDays : null,
    timesPerWeek: values.frequencyType === 'timesPerWeek' ? values.timesPerWeek : null,
  }
}

type HabitFormProps = {
  habit?: Habit
  submitLabel: string
  cancelTo: string
  pending: boolean
  error: unknown
  onSubmit: (input: HabitInput) => void
}

export function HabitForm({ habit, submitLabel, cancelTo, pending, error, onSubmit }: HabitFormProps) {
  const [values, setValues] = useState<FormValues>(() => (habit ? valuesFrom(habit) : newHabitValues))
  const set = <K extends keyof FormValues>(key: K, value: FormValues[K]) =>
    setValues((current) => ({ ...current, [key]: value }))

  function toggleWeekDay(day: WeekDay) {
    set('weekDays', values.weekDays.includes(day) ? values.weekDays.filter((d) => d !== day) : [...values.weekDays, day])
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    onSubmit(toInput(values))
  }

  return (
    <form className="flex flex-col gap-6" onSubmit={handleSubmit} noValidate>
      <div className="flex flex-col gap-2">
        <Label htmlFor="name">Nome</Label>
        <Input
          id="name"
          value={values.name}
          onChange={(e) => set('name', e.target.value)}
          maxLength={80}
          placeholder="Ex.: Ler 10 páginas"
          autoFocus={!habit}
        />
      </div>

      <div className="flex flex-col gap-2">
        <Label htmlFor="description">
          Descrição <span className="font-normal text-muted-foreground">(opcional)</span>
        </Label>
        <Textarea
          id="description"
          value={values.description}
          onChange={(e) => set('description', e.target.value)}
          maxLength={500}
          rows={3}
        />
      </div>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 text-sm font-medium">Cor</legend>
        <div className="flex flex-wrap gap-2">
          {colorOptions.map((option) => (
            <button
              key={option.value}
              type="button"
              aria-label={option.label}
              aria-pressed={values.color === option.value}
              onClick={() => set('color', option.value)}
              className={cn(
                'size-8 rounded-full ring-offset-2 ring-offset-background transition',
                habitColorClasses[option.value],
                values.color === option.value ? 'ring-2 ring-foreground' : 'hover:scale-110',
              )}
            />
          ))}
        </div>
      </fieldset>

      <fieldset className="flex flex-col gap-3">
        <legend className="mb-2 text-sm font-medium">Frequência</legend>
        <div className="flex flex-wrap gap-2">
          {frequencyOptions.map((option) => (
            <ChoiceButton
              key={option.value}
              selected={values.frequencyType === option.value}
              onClick={() => set('frequencyType', option.value)}
            >
              {option.label}
            </ChoiceButton>
          ))}
        </div>

        {values.frequencyType === 'weekDays' && (
          <div className="flex flex-wrap gap-1" role="group" aria-label="Dias da semana">
            {weekDays.map((day) => (
              <ChoiceButton
                key={day.value}
                selected={values.weekDays.includes(day.value)}
                onClick={() => toggleWeekDay(day.value)}
                className="min-w-12"
              >
                {day.short}
              </ChoiceButton>
            ))}
          </div>
        )}

        {values.frequencyType === 'timesPerWeek' && (
          <div className="flex flex-wrap items-center gap-1" role="group" aria-label="Vezes por semana">
            {Array.from({ length: MAX_TIMES_PER_WEEK }, (_, i) => i + 1).map((times) => (
              <ChoiceButton
                key={times}
                selected={values.timesPerWeek === times}
                onClick={() => set('timesPerWeek', times)}
                className="min-w-10"
              >
                {times}
              </ChoiceButton>
            ))}
            <span className="ml-2 text-sm text-muted-foreground">
              {values.timesPerWeek === 1 ? 'vez' : 'vezes'} por semana
            </span>
          </div>
        )}
      </fieldset>

      {error != null && <ErrorBox error={error} />}

      <div className="flex gap-2">
        <Button type="submit" disabled={pending}>
          {pending ? 'Salvando…' : submitLabel}
        </Button>
        <Button variant="ghost" asChild>
          <Link to={cancelTo}>Cancelar</Link>
        </Button>
      </div>
    </form>
  )
}
