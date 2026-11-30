// Tipos das respostas da API (ver src/Ritmo.Api/Habits/HabitContracts.cs e Auth/AuthContracts.cs).

export type User = {
  email: string
}

export type HabitColor = 'green' | 'teal' | 'blue' | 'purple' | 'pink' | 'red' | 'orange' | 'yellow'

export type FrequencyType = 'daily' | 'weekDays' | 'timesPerWeek'

export type WeekDay = 'monday' | 'tuesday' | 'wednesday' | 'thursday' | 'friday' | 'saturday' | 'sunday'

export type Habit = {
  id: number
  name: string
  description: string | null
  color: HabitColor
  frequencyType: FrequencyType
  weekDays: WeekDay[]
  timesPerWeek: number | null
  isArchived: boolean
  createdOn: string
  currentStreak: number
}

export type HabitDetails = {
  today: string
  habit: Habit
  longestStreak: number
  completionRate30: number | null
  completionRate90: number | null
  /** Dias cumpridos nos últimos 12 meses (yyyy-MM-dd). */
  checkIns: string[]
}

/** Corpo de POST /api/habits e PUT /api/habits/{id}. */
export type HabitInput = {
  name: string
  description: string | null
  color: HabitColor
  frequencyType: FrequencyType
  weekDays: WeekDay[] | null
  timesPerWeek: number | null
}

export type WeekProgress = {
  done: number
  target: number
}

export type AgendaItem = {
  id: number
  name: string
  color: HabitColor
  frequencyType: FrequencyType
  done: boolean
  weekProgress: WeekProgress | null
}

export type Agenda = {
  /** Dia exibido, no formato yyyy-MM-dd. */
  date: string
  /** "Hoje" em Brasília, calculado pela API. */
  today: string
  habits: AgendaItem[]
}
