import { useSearchParams } from 'react-router'
import { dominicanToday, presetLabels, presetPeriod, validRange } from './model'
import type { Period, PeriodPreset } from './model'

const presets = Object.keys(presetLabels) as PeriodPreset[]

export function usePeriodParams(prefix = '') {
  const [params, setParams] = useSearchParams()
  const today = dominicanToday()
  const preset = (presets.includes(params.get(prefix + 'periodo') as PeriodPreset) ? params.get(prefix + 'periodo') : 'month') as PeriodPreset
  const period: Period = preset === 'custom' ? { from: params.get(prefix + 'desde') ?? '', to: params.get(prefix + 'hasta') ?? '' } : presetPeriod(preset, today)
  const update = (changes: Record<string, string>) => setParams((current) => {
    const next = new URLSearchParams(current)
    for (const [key, value] of Object.entries(changes)) if (value) next.set(key, value); else next.delete(key)
    next.delete('pagina')
    return next
  }, { replace: true })
  return { params, preset, period, valid: validRange(period.from, period.to), update,
    setPreset: (value: PeriodPreset) => update(value === 'custom' ? { [prefix + 'periodo']: value, [prefix + 'desde']: period.from, [prefix + 'hasta']: period.to } : { [prefix + 'periodo']: value === 'month' ? '' : value, [prefix + 'desde']: '', [prefix + 'hasta']: '' }) }
}

export type PeriodState = ReturnType<typeof usePeriodParams>
