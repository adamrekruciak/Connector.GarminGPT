export interface GarminActivitySummary {
  activityId: number
  activityName: string
  activityType: string | null
  eventType: string | null
  description: string | null
  locationName: string | null
  startTimeLocal: string
  distance: number | null
  duration: number | null
  movingDuration: number | null
  elapsedDuration: number | null
  elevationGain: number | null
  elevationLoss: number | null
  averageSpeed: number | null
  averageGradeAdjustedSpeed: number | null
  averageHR: number | null
  maxHR: number | null
  averageRunCadence: number | null
  averagePower: number | null
  maxPower: number | null
  normalizedPower: number | null
  strideLength: number | null
  groundContactTime: number | null
  verticalOscillation: number | null
  verticalRatio: number | null
  vo2Max: number | null
  aerobicTrainingEffect: number | null
  anaerobicTrainingEffect: number | null
  trainingEffectLabel: string | null
  trainingLoad: number | null
  calories: number | null
  feel: number | null
  rpe: number | null
}

export interface GarminLap {
  number: number
  distance: number
  duration: number
  averageSpeed: number | null
  averageHR: number | null
  maxHR: number | null
  averageCadence: number | null
  elevationGain: number | null
}

export interface GarminHeartRateZone {
  zone: number
  minHR: number
  maxHR: number | null
  seconds: number
}

export interface GarminActivityDetails {
  summary: GarminActivitySummary
  laps: GarminLap[]
  heartRateZones: GarminHeartRateZone[]
}
