import { useEffect, useMemo, useRef } from 'react'
import { addDays, formatLong, formatMonth, startOfWeek } from '@/lib/dates'
import { habitColorClasses } from '@/lib/habitColors'
import { isScheduledOn } from '@/lib/habits'
import type { Habit } from '@/lib/types'
import { cn } from '@/lib/utils'

type HeatmapProps = {
  habit: Habit
  today: string
  checkIns: string[]
}

const rowLabels = ['seg', '', 'qua', '', 'sex', '', '']

/**
 * Calendário dos últimos 12 meses no estilo do gráfico de contribuições do GitHub:
 * cada coluna é uma semana (segunda a domingo), e o dia cumprido aparece na cor do hábito.
 */
export function Heatmap({ habit, today, checkIns }: HeatmapProps) {
  const scrollRef = useRef<HTMLDivElement>(null)
  const done = useMemo(() => new Set(checkIns), [checkIns])

  const weeks = useMemo(() => {
    const firstWeek = startOfWeek(addDays(today, -364))
    const result: string[][] = []
    for (let week = firstWeek; week <= today; week = addDays(week, 7)) {
      result.push(Array.from({ length: 7 }, (_, i) => addDays(week, i)))
    }
    return result
  }, [today])

  // Abre mostrando as semanas mais recentes (à direita).
  useEffect(() => {
    const element = scrollRef.current
    if (element) {
      element.scrollLeft = element.scrollWidth
    }
  }, [weeks])

  return (
    <div
      ref={scrollRef}
      className="overflow-x-auto pb-2"
      role="img"
      aria-label={`Calendário dos últimos 12 meses: ${checkIns.length} dias cumpridos.`}
    >
      <div className="inline-flex gap-[3px]">
        {/* Rótulos dos dias fixos à esquerda enquanto o calendário rola */}
        <div className="sticky left-0 z-10 flex flex-col gap-[3px] bg-card pt-5 pr-1 text-[10px] leading-[11px] text-muted-foreground">
          {rowLabels.map((label, i) => (
            <span key={i} className="h-[11px]">
              {label}
            </span>
          ))}
        </div>

        {weeks.map((days, index) => {
          const previousMonth = index > 0 ? formatMonth(weeks[index - 1][0]) : null
          const month = formatMonth(days[0])
          return (
            <div key={days[0]} className="flex flex-col gap-[3px]">
              <span className="h-4 text-[10px] whitespace-nowrap text-muted-foreground">
                {month !== previousMonth ? month : ''}
              </span>
              {days.map((day) => (
                <DayCell key={day} habit={habit} day={day} today={today} done={done.has(day)} />
              ))}
            </div>
          )
        })}
      </div>
    </div>
  )
}

function DayCell({ habit, day, today, done }: { habit: Habit; day: string; today: string; done: boolean }) {
  const outsideRange = day < habit.createdOn || day > today
  if (outsideRange) {
    return <span className="size-[11px]" />
  }

  const scheduled = isScheduledOn(habit, day)
  const status = done ? 'feito' : scheduled ? 'não feito' : 'não previsto'

  return (
    <span
      title={`${formatLong(day)}: ${status}`}
      className={cn(
        'size-[11px] rounded-[2px]',
        done ? habitColorClasses[habit.color] : scheduled ? 'bg-muted-foreground/20' : 'bg-muted-foreground/8',
        day === today && 'ring-1 ring-foreground/60',
      )}
    />
  )
}
