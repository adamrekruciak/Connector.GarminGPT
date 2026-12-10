export const queryKeys = {
  garmin: {
    all: ['garmin'] as const,
    activities: () => [...queryKeys.garmin.all, 'activities'] as const,
    activitiesPage: (start: number, limit: number) =>
      [...queryKeys.garmin.activities(), { start, limit }] as const,
    activityDetails: (activityId: number) =>
      [...queryKeys.garmin.activities(), 'details', activityId] as const,
  },
}
