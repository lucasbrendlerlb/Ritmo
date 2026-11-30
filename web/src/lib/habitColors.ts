import type { HabitColor } from './types'

// O Tailwind só gera as classes que aparecem escritas por inteiro no código;
// por isso cada cor tem a classe completa, e não algo como `bg-${cor}-500`.
export const habitColorClasses: Record<HabitColor, string> = {
  green: 'bg-emerald-500',
  teal: 'bg-teal-500',
  blue: 'bg-sky-500',
  purple: 'bg-violet-500',
  pink: 'bg-pink-500',
  red: 'bg-red-500',
  orange: 'bg-orange-500',
  yellow: 'bg-amber-400',
}
