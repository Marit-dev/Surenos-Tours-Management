import { useCallback } from 'react'
import { useResource, useSettled } from '../../hooks/useResource'
import { transportApi } from '../../services/transport'
import type { ServiceQuery } from '../../types/transport'
import type { LegValues } from './model'
import { toInstant } from './model'

export function useService(id: string, revision = 0) {
  const load = useCallback((signal: AbortSignal) => transportApi.get(id, signal), [id])
  return useResource(JSON.stringify([id, revision]), load)
}
export function useServiceList(query: ServiceQuery, revision: number, valid = true) {
  const key = JSON.stringify(query)
  const settled = useSettled(query.search)
  const load = useCallback((signal: AbortSignal) => transportApi.list(JSON.parse(key) as ServiceQuery, signal), [key])
  return useResource(JSON.stringify([key, revision]), load, valid && settled)
}
export function useAvailability(leg: LegValues, passengers: string, enabled: boolean, revision: number) {
  const departureAt = toInstant(leg.departure), arrivalAt = toInstant(leg.arrival)
  const count = Number(passengers), excludeLegId = leg.original?.id
  const valid = enabled && !!departureAt && !!arrivalAt && arrivalAt > departureAt && /^\d+$/.test(passengers) && count >= 1 && count <= 2147483647
  const key = JSON.stringify([departureAt, arrivalAt, count, excludeLegId, revision])
  const settled = useSettled(key)
  const load = useCallback((signal: AbortSignal) => transportApi.availability({ departureAt: departureAt!, arrivalAt: arrivalAt!, passengerCount: count, ...(excludeLegId ? { excludeLegId } : {}) }, signal), [departureAt, arrivalAt, count, excludeLegId])
  return { ...useResource(key, load, valid && settled), valid }
}
