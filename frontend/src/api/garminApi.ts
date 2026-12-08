import { httpClient } from './httpClient'
import type { GarminActivity } from '../types/GarminActivity'

export const garminApi = {
  async getActivities(
    start = 0,
    limit = 20,
    signal?: AbortSignal,
  ): Promise<GarminActivity[]> {
    const response = await httpClient.get<GarminActivity[]>('/garmin/activities', {
      params: { start, limit },
      signal,
    })

    return response.data
  },
}
