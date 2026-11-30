import type { ComponentProps } from 'react'
import { cn } from '@/lib/utils'

type ChoiceButtonProps = ComponentProps<'button'> & { selected: boolean }

/** Botão de escolha (liga/desliga), usado nos seletores de frequência, dias e meta. */
export function ChoiceButton({ selected, className, ...props }: ChoiceButtonProps) {
  return (
    <button
      type="button"
      aria-pressed={selected}
      className={cn(
        'rounded-lg border px-3 py-1.5 text-sm transition-colors',
        selected ? 'border-primary bg-primary text-primary-foreground' : 'hover:bg-muted',
        className,
      )}
      {...props}
    />
  )
}
