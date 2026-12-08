import { keepPreviousData, useQuery } from '@tanstack/vue-query'
import { computed, toValue, type MaybeRefOrGetter } from 'vue'

import { garminApi } from '../api/garminApi'
import { queryKeys } from '../api/queryKeys'

export const DEFAULT_ACTIVITIES_LIMIT = 20

export function useGarminActivities(
  start: MaybeRefOrGetter<number> = 0,
  limit: MaybeRefOrGetter<number> = DEFAULT_ACTIVITIES_LIMIT,
) {
  return useQuery({
    queryKey: computed(() => queryKeys.garmin.activitiesPage(toValue(start), toValue(limit))),
    queryFn: ({ signal }) => garminApi.getActivities(toValue(start), toValue(limit), signal),
    placeholderData: keepPreviousData,
  })
}
