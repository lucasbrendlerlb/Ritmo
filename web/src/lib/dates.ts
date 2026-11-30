/**
 * Datas "puras" (yyyy-MM-dd), sem hora nem fuso. Quem decide que dia é hoje é a API (fuso de Brasília);
 * aqui só fazemos contas de calendário. Por isso tudo usa UTC: assim o fuso do navegador não muda o dia.
 */

function toUtcDate(date: string): Date {
  return new Date(`${date}T00:00:00Z`)
}

export function addDays(date: string, days: number): string {
  const result = toUtcDate(date)
  result.setUTCDate(result.getUTCDate() + days)
  return result.toISOString().slice(0, 10)
}

/** 0 = domingo ... 6 = sábado (como no JavaScript). */
export function dayOfWeek(date: string): number {
  return toUtcDate(date).getUTCDay()
}

/** Segunda-feira da semana da data (as semanas vão de segunda a domingo, como na API). */
export function startOfWeek(date: string): string {
  return addDays(date, -((dayOfWeek(date) + 6) % 7))
}

const monthFormat = new Intl.DateTimeFormat('pt-BR', { month: 'short', timeZone: 'UTC' })

/** "nov." */
export function formatMonth(date: string): string {
  return monthFormat.format(toUtcDate(date))
}

const longFormat = new Intl.DateTimeFormat('pt-BR', {
  weekday: 'long',
  day: 'numeric',
  month: 'long',
  timeZone: 'UTC',
})

const dateFormat = new Intl.DateTimeFormat('pt-BR', { day: 'numeric', month: 'long', year: 'numeric', timeZone: 'UTC' })

/** "30 de novembro de 2026" */
export function formatDate(date: string): string {
  return dateFormat.format(toUtcDate(date))
}

const weekdayFormat =new Intl.DateTimeFormat('pt-BR', { weekday: 'short', timeZone: 'UTC' })

/** "segunda-feira, 30 de novembro" */
export function formatLong(date: string): string {
  return longFormat.format(toUtcDate(date))
}

/** "seg." */
export function formatWeekday(date: string): string {
  return weekdayFormat.format(toUtcDate(date))
}

/** "30" */
export function formatDay(date: string): string {
  return String(toUtcDate(date).getUTCDate())
}
