import { httpClient } from './httpClient'
import type { GarminActivity } from '../types/GarminActivity'
import type { GarminActivityDetails } from '../types/GarminActivityDetails'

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

  async getActivityDetails(activityId: number, signal?: AbortSignal): Promise<GarminActivityDetails> {
    const response = await httpClient.get<GarminActivityDetails>(`/garmin/activities/${activityId}`, {
      signal,
    })

    return response.data
  },
}
