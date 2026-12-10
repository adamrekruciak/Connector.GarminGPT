const EMPTY_VALUE = '—'

const LOCALE = 'pl-PL'

type Maybe<T> = T | null | undefined

const distanceFormatter = new Intl.NumberFormat(LOCALE, {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
})

const dateFormatter = new Intl.DateTimeFormat(LOCALE, {
  dateStyle: 'medium',
  timeStyle: 'short',
})

const LOCAL_DATE_TIME_PATTERN =
  /^(\d{4})-(\d{2})-(\d{2})[ T](\d{2}):(\d{2})(?::(\d{2}))?/

function isFiniteNumber(value: Maybe<number>): value is number {
  return typeof value === 'number' && Number.isFinite(value)
}

function pad(value: number): string {
  return value.toString().padStart(2, '0')
}

export function formatDistance(meters: Maybe<number>): string {
  if (!isFiniteNumber(meters) || meters < 0) {
    return EMPTY_VALUE
  }

  return `${distanceFormatter.format(meters / 1000)} km`
}

export function formatDuration(seconds: Maybe<number>): string {
  if (!isFiniteNumber(seconds) || seconds < 0) {
    return EMPTY_VALUE
  }

  const total = Math.round(seconds)
  const hours = Math.floor(total / 3600)
  const minutes = Math.floor((total % 3600) / 60)
  const remainingSeconds = total % 60

  return [hours, minutes, remainingSeconds].map(pad).join(':')
}

export function formatPace(
  distanceMeters: Maybe<number>,
  durationSeconds: Maybe<number>,
): string {
  if (
    !isFiniteNumber(distanceMeters) ||
    !isFiniteNumber(durationSeconds) ||
    distanceMeters <= 0 ||
    durationSeconds <= 0
  ) {
    return EMPTY_VALUE
  }

  const secondsPerKm = Math.round(durationSeconds / (distanceMeters / 1000))
  const minutes = Math.floor(secondsPerKm / 60)
  const seconds = secondsPerKm % 60

  return `${minutes}:${pad(seconds)} /km`
}

export function formatHeartRate(bpm: Maybe<number>): string {
  if (!isFiniteNumber(bpm) || bpm <= 0) {
    return EMPTY_VALUE
  }

  return `${Math.round(bpm)} bpm`
}

function parseLocalDateTime(value: Maybe<string>): Date | null {
  const match = value ? LOCAL_DATE_TIME_PATTERN.exec(value.trim()) : null

  if (!match) {
    return null
  }

  const [year, month, day, hours, minutes, seconds] = match
    .slice(1)
    .map((part) => (part === undefined ? 0 : Number(part)))

  const date = new Date(year, month - 1, day, hours, minutes, seconds)

  const isExact =
    date.getFullYear() === year &&
    date.getMonth() === month - 1 &&
    date.getDate() === day &&
    date.getHours() === hours &&
    date.getMinutes() === minutes &&
    date.getSeconds() === seconds

  return isExact ? date : null
}

export function formatDate(value: Maybe<string>): string {
  if (!value) {
    return EMPTY_VALUE
  }

  const date = parseLocalDateTime(value)

  return date ? dateFormatter.format(date) : value
}

const speedFormatter = new Intl.NumberFormat(LOCALE, {
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
})

export function formatSpeed(metersPerSecond: Maybe<number>): string {
  if (!isFiniteNumber(metersPerSecond) || metersPerSecond <= 0) {
    return EMPTY_VALUE
  }

  return `${speedFormatter.format(metersPerSecond * 3.6)} km/h`
}

export function formatShortDuration(seconds: Maybe<number>): string {
  if (!isFiniteNumber(seconds) || seconds < 0) {
    return EMPTY_VALUE
  }

  const total = Math.round(seconds)
  const hours = Math.floor(total / 3600)
  const minutes = Math.floor((total % 3600) / 60)
  const remainingSeconds = pad(total % 60)

  return hours > 0
    ? `${hours}:${pad(minutes)}:${remainingSeconds}`
    : `${minutes}:${remainingSeconds}`
}
