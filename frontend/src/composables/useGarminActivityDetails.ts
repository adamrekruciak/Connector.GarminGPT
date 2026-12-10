import { useQuery } from '@tanstack/vue-query'
import { computed, toValue, type MaybeRefOrGetter } from 'vue'

import { garminApi } from '../api/garminApi'
import { queryKeys } from '../api/queryKeys'

export function useGarminActivityDetails(activityId: MaybeRefOrGetter<number | null>) {
  return useQuery({
    queryKey: computed(() => queryKeys.garmin.activityDetails(toValue(activityId) ?? 0)),
    queryFn: ({ signal }) => {
      const id = toValue(activityId)

      if (id === null) {
        throw new Error('Nie wybrano treningu.')
      }

      return garminApi.getActivityDetails(id, signal)
    },
    enabled: computed(() => toValue(activityId) !== null),
  })
}
