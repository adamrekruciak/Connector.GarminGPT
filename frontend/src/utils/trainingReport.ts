import type {
  GarminActivityDetails,
  GarminActivitySummary,
  GarminHeartRateZone,
  GarminLap,
} from '../types/GarminActivityDetails'
import {
  formatDate,
  formatDistance,
  formatHeartRate,
  formatPace,
  formatShortDuration,
  formatSpeed,
} from './activityFormatters'

const EMPTY_VALUE = '—'

const ACTIVITY_TYPES: Record<string, string> = {
  running: 'bieg',
  street_running: 'bieg uliczny',
  track_running: 'bieg na bieżni',
  trail_running: 'bieg w terenie',
  treadmill_running: 'bieżnia mechaniczna',
  indoor_running: 'bieg w hali',
  walking: 'spacer',
  hiking: 'wędrówka',
  cycling: 'kolarstwo',
  road_biking: 'kolarstwo szosowe',
  mountain_biking: 'kolarstwo górskie',
  indoor_cycling: 'rower stacjonarny',
  lap_swimming: 'pływanie na basenie',
  open_water_swimming: 'pływanie na otwartym akwenie',
  strength_training: 'trening siłowy',
}

const TRAINING_EFFECT_LABELS: Record<string, string> = {
  RECOVERY: 'regeneracja',
  AEROBIC_BASE: 'baza tlenowa',
  TEMPO: 'tempo',
  LACTATE_THRESHOLD: 'próg mleczanowy',
  THRESHOLD: 'próg',
  VO2MAX: 'VO2 max',
  ANAEROBIC_CAPACITY: 'pojemność beztlenowa',
  SPEED: 'szybkość',
}

const EVENT_TYPES: Record<string, string> = {
  race: 'zawody',
  training: 'trening',
  specialEvent: 'wydarzenie specjalne',
  recreation: 'rekreacja',
  fitness: 'fitness',
  touring: 'turystyka',
  transportation: 'dojazd',
}

const FEEL_LABELS: Record<number, string> = {
  1: 'bardzo słabo',
  2: 'słabo',
  3: 'normalnie',
  4: 'dobrze',
  5: 'bardzo dobrze',
}

const PACE_SPORTS = ['running', 'walking', 'hiking']

const decimalFormatter = new Intl.NumberFormat('pl-PL', { maximumFractionDigits: 1 })
const metersFormatter = new Intl.NumberFormat('pl-PL', { minimumFractionDigits: 2, maximumFractionDigits: 2 })

function usesPace(activityType: string | null): boolean {
  return activityType !== null && PACE_SPORTS.some((sport) => activityType.includes(sport))
}

function describeActivityType(activityType: string | null): string | null {
  if (!activityType) {
    return null
  }

  return ACTIVITY_TYPES[activityType] ?? activityType.replaceAll('_', ' ')
}

function formatIntensity(distance: number | null, duration: number | null, pace: boolean): string {
  if (pace) {
    return formatPace(distance, duration)
  }

  return distance && duration ? formatSpeed(distance / duration) : EMPTY_VALUE
}

function formatRounded(value: number | null): string | null {
  return value === null ? null : Math.round(value).toString()
}

function bulletLine(label: string, value: string | null): string | null {
  return value && value !== EMPTY_VALUE ? `- ${label}: ${value}` : null
}

function compact(values: (string | null | undefined)[]): string[] {
  return values.filter((value): value is string => Boolean(value))
}

function describeKind(summary: GarminActivitySummary): string | null {
  const event = summary.eventType ? EVENT_TYPES[summary.eventType] : undefined
  const parts = compact([describeActivityType(summary.activityType), event])

  return parts.length > 0 ? parts.join(', ') : null
}

function withUnit(value: number | null, unit: string, formatter: (value: number) => string = formatNumber): string | null {
  return value === null ? null : `${formatter(value)} ${unit}`
}

function formatNumber(value: number): string {
  return decimalFormatter.format(value)
}

function describeElevation(summary: GarminActivitySummary): string | null {
  const parts = compact([
    withUnit(summary.elevationGain, 'm', (value) => `+${Math.round(value)}`),
    withUnit(summary.elevationLoss, 'm', (value) => `-${Math.round(value)}`),
  ])

  return parts.length > 0 ? parts.join(' / ') : null
}

function describePower(summary: GarminActivitySummary): string | null {
  const parts = compact([
    withUnit(summary.averagePower, 'W', (value) => `śr. ${Math.round(value)}`),
    withUnit(summary.maxPower, 'W', (value) => `maks. ${Math.round(value)}`),
    withUnit(summary.normalizedPower, 'W', (value) => `znormalizowana ${Math.round(value)}`),
  ])

  return parts.length > 0 ? parts.join(', ') : null
}

function describeTrainingEffect(summary: GarminActivitySummary): string | null {
  if (summary.aerobicTrainingEffect === null) {
    return null
  }

  const label = summary.trainingEffectLabel
    ? ` (${TRAINING_EFFECT_LABELS[summary.trainingEffectLabel] ?? summary.trainingEffectLabel})`
    : ''
  const anaerobic =
    summary.anaerobicTrainingEffect !== null
      ? `, beztlenowy ${decimalFormatter.format(summary.anaerobicTrainingEffect)}`
      : ''

  return `tlenowy ${decimalFormatter.format(summary.aerobicTrainingEffect)}${label}${anaerobic}`
}

function describeWatchFeelings(summary: GarminActivitySummary): string | null {
  const parts = compact([
    summary.feel !== null ? `samopoczucie ${summary.feel}/5 (${FEEL_LABELS[summary.feel] ?? '?'})` : null,
    summary.rpe !== null ? `RPE ${summary.rpe}/10` : null,
  ])

  return parts.length > 0 ? parts.join(', ') : null
}

function runningDynamicsSection(summary: GarminActivitySummary): string[] {
  const lines = compact([
    bulletLine('Długość kroku', withUnit(summary.strideLength, 'm', (value) => metersFormatter.format(value / 100))),
    bulletLine('Czas kontaktu z podłożem', withUnit(summary.groundContactTime, 'ms', (value) => `${Math.round(value)}`)),
    bulletLine('Odchylenie pionowe', withUnit(summary.verticalOscillation, 'cm')),
    bulletLine('Vertical ratio', withUnit(summary.verticalRatio, '%')),
  ])

  return lines.length > 0 ? ['## Dynamika biegu', ...lines] : []
}

function summarySection(summary: GarminActivitySummary, pace: boolean): string[] {
  const gradeAdjustedPace =
    pace && summary.averageGradeAdjustedSpeed
      ? formatPace(1000, 1000 / summary.averageGradeAdjustedSpeed)
      : null

  const heartRate =
    summary.averageHR !== null
      ? `śr. ${formatHeartRate(summary.averageHR)}, maks. ${formatHeartRate(summary.maxHR)}`
      : null

  const cadence =
    summary.averageRunCadence !== null ? `${formatRounded(summary.averageRunCadence)} kroków/min` : null

  return compact([
    '## Podsumowanie',
    bulletLine('Rodzaj', describeKind(summary)),
    bulletLine('Dystans', formatDistance(summary.distance)),
    bulletLine('Czas treningu', formatShortDuration(summary.duration)),
    bulletLine('Czas w ruchu', formatShortDuration(summary.movingDuration)),
    bulletLine('Czas całkowity (z przerwami)', formatShortDuration(summary.elapsedDuration)),
    bulletLine(
      pace ? 'Średnie tempo' : 'Średnia prędkość',
      formatIntensity(summary.distance, summary.duration, pace),
    ),
    bulletLine('Tempo skorygowane o nachylenie', gradeAdjustedPace),
    bulletLine('Tętno', heartRate),
    bulletLine('Kadencja', cadence),
    bulletLine('Moc', describePower(summary)),
    bulletLine('Przewyższenia', describeElevation(summary)),
    bulletLine('VO₂max', withUnit(summary.vo2Max, 'ml/kg/min')),
    bulletLine('Training Effect', describeTrainingEffect(summary)),
    bulletLine('Obciążenie treningowe', formatRounded(summary.trainingLoad)),
    bulletLine('Kalorie', withUnit(summary.calories, 'kcal', (value) => `${Math.round(value)}`)),
    bulletLine('Odczucia zapisane w zegarku', describeWatchFeelings(summary)),
  ])
}

function lapsSection(laps: GarminLap[], pace: boolean): string[] {
  const cadenceUnit = pace ? 'kroki/min' : 'obr./min'

  if (laps.length === 0) {
    return []
  }

  const rows = laps.map((lap) => {
    const cells = [
      lap.number.toString(),
      formatDistance(lap.distance),
      formatShortDuration(lap.duration),
      formatIntensity(lap.distance, lap.duration, pace),
      `${lap.averageHR ?? EMPTY_VALUE} / ${lap.maxHR ?? EMPTY_VALUE}`,
      formatRounded(lap.averageCadence) ?? EMPTY_VALUE,
    ]

    return `| ${cells.join(' | ')} |`
  })

  return [
    '## Międzyczasy (okrążenia)',
    `| # | Dystans | Czas | ${pace ? 'Tempo' : 'Prędkość'} | Tętno śr./maks. | Kadencja (${cadenceUnit}) |`,
    '|---|---|---|---|---|---|',
    ...rows,
  ]
}

function zonesSection(zones: GarminHeartRateZone[]): string[] {
  if (zones.length === 0) {
    return []
  }

  const totalSeconds = zones.reduce((sum, zone) => sum + zone.seconds, 0)

  return [
    '## Czas w strefach tętna',
    ...zones.map((zone) => {
      const name = zone.zone === 0 ? 'Poniżej strefy 1' : `Strefa ${zone.zone}`
      const range = zone.maxHR !== null ? `${zone.minHR}–${zone.maxHR} bpm` : `od ${zone.minHR} bpm`
      const share = totalSeconds > 0 ? Math.round((zone.seconds / totalSeconds) * 100) : 0

      return `- ${name} (${range}): ${formatShortDuration(zone.seconds)} (${share}%)`
    }),
  ]
}

function headerSection(summary: GarminActivitySummary): string[] {
  const context = compact([formatDate(summary.startTimeLocal), summary.locationName]).join(' · ')

  return compact([
    `# Trening: ${summary.activityName || 'bez nazwy'}`,
    context,
    summary.description ? `Notatka z Garmina: ${summary.description}` : null,
  ])
}

export interface TrainingNotes {
  conditions: string
  feelings: string
}

function notesSection(title: string, text: string): string[] {
  const trimmed = text.trim()

  return trimmed ? [title, trimmed] : []
}

export function buildTrainingReport(details: GarminActivityDetails, notes: TrainingNotes): string {
  const { summary } = details
  const pace = usesPace(summary.activityType)

  return [
    headerSection(summary),
    summarySection(summary, pace),
    runningDynamicsSection(summary),
    lapsSection(details.laps, pace),
    zonesSection(details.heartRateZones),
    notesSection('## Warunki', notes.conditions),
    notesSection('## Moje odczucia', notes.feelings),
  ]
    .filter((section) => section.length > 0)
    .map((section) => section.join('\n'))
    .join('\n\n')
}
