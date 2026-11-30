import { dayOfWeek } from './dates'
import type { FrequencyType, Habit, HabitColor, WeekDay } from './types'

/** Semana brasileira: segunda a domingo. */
export const weekDays: { value: WeekDay; short: string }[] = [
  { value: 'monday', short: 'seg' },
  { value: 'tuesday', short: 'ter' },
  { value: 'wednesday', short: 'qua' },
  { value: 'thursday', short: 'qui' },
  { value: 'friday', short: 'sex' },
  { value: 'saturday', short: 'sáb' },
  { value: 'sunday', short: 'dom' },
]

export const frequencyOptions: { value: FrequencyType; label: string }[] = [
  { value: 'daily', label: 'Todos os dias' },
  { value: 'weekDays', label: 'Dias da semana' },
  { value: 'timesPerWeek', label: 'X vezes por semana' },
]

export const colorOptions: { value: HabitColor; label: string }[] = [
  { value: 'green', label: 'Verde' },
  { value: 'teal', label: 'Verde-azulado' },
  { value: 'blue', label: 'Azul' },
  { value: 'purple', label: 'Roxo' },
  { value: 'pink', label: 'Rosa' },
  { value: 'red', label: 'Vermelho' },
  { value: 'orange', label: 'Laranja' },
  { value: 'yellow', label: 'Amarelo' },
]

/** Máximo da meta semanal (7 vezes é o mesmo que diária). Mesma regra da API. */
export const MAX_TIMES_PER_WEEK = 6

/** "Todos os dias", "seg, qua e sex", "3 vezes por semana" */
export function describeFrequency(habit: Pick<Habit, 'frequencyType' | 'weekDays' | 'timesPerWeek'>): string {
  switch (habit.frequencyType) {
    case 'daily':
      return 'Todos os dias'
    case 'weekDays':
      return joinWithE(weekDays.filter((d) => habit.weekDays.includes(d.value)).map((d) => d.short))
    case 'timesPerWeek':
      return habit.timesPerWeek === 1 ? '1 vez por semana' : `${habit.timesPerWeek} vezes por semana`
  }
}

/** "5 dias", "1 semana" */
export function formatStreak(habit: Pick<Habit, 'frequencyType'>, count: number): string {
  const [singular, plural] = habit.frequencyType === 'timesPerWeek' ? ['semana', 'semanas'] : ['dia', 'dias']
  return `${count} ${count === 1 ? singular : plural}`
}

/** "85%" ou "—" quando ainda não há nada previsto no período. */
export function formatRate(rate: number | null): string {
  return rate === null ? '—' : `${Math.round(rate * 100)}%`
}

/** Se o dia é previsto (mesma regra da API). Para hábitos semanais, qualquer dia conta. */
export function isScheduledOn(habit: Pick<Habit, 'frequencyType' | 'weekDays'>, date: string): boolean {
  if (habit.frequencyType !== 'weekDays') {
    return true
  }

  const day = weekDays[(dayOfWeek(date) + 6) % 7].value
  return habit.weekDays.includes(day)
}

function joinWithE(items: string[]): string {
  return items.length <= 1 ? items.join('') : `${items.slice(0, -1).join(', ')} e ${items.at(-1)}`
}
