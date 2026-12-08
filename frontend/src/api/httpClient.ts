import axios, { AxiosError } from 'axios'

export const httpClient = axios.create({
  baseURL: '/api',
  timeout: 30_000,
  headers: {
    Accept: 'application/json',
  },
})

const FALLBACK_MESSAGE = 'Wystąpił nieoczekiwany błąd. Spróbuj ponownie.'

interface ProblemDetails {
  type?: string
  title?: string
  detail?: string
  status?: number
}

function isProblemDetails(value: unknown): value is ProblemDetails {
  return typeof value === 'object' && value !== null && ('title' in value || 'detail' in value)
}

function nonEmpty(value: unknown): string | undefined {
  return typeof value === 'string' && value.trim() !== '' ? value.trim() : undefined
}

export function isClientError(error: unknown): boolean {
  if (!axios.isAxiosError(error) || !error.response) {
    return false
  }

  const { status } = error.response

  return status >= 400 && status < 500
}

export function getErrorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    if (error.code === AxiosError.ERR_CANCELED) {
      return 'Żądanie zostało anulowane.'
    }

    if (error.response) {
      const { data, status } = error.response

      if (isProblemDetails(data)) {
        const message = nonEmpty(data.detail) ?? nonEmpty(data.title)

        if (message) {
          return message
        }
      }

      if (status === 502 || status === 503 || status === 504) {
        return `Serwer jest niedostępny (HTTP ${status}). Sprawdź, czy backend jest uruchomiony.`
      }

      return `Serwer zwrócił błąd (HTTP ${status}).`
    }

    if (error.code === AxiosError.ECONNABORTED || error.code === AxiosError.ETIMEDOUT) {
      return 'Serwer nie odpowiedział w wymaganym czasie. Spróbuj ponownie.'
    }

    return 'Brak połączenia z serwerem. Sprawdź połączenie sieciowe i czy backend jest uruchomiony.'
  }

  if (error instanceof Error) {
    return nonEmpty(error.message) ?? FALLBACK_MESSAGE
  }

  return FALLBACK_MESSAGE
}
