export interface GarminActivity {
  activityId: number
  activityName: string
  startTimeLocal: string
  distance: number | null
  duration: number | null
  averageHR: number | null
  maxHR: number | null
}
