import { oneHourLater, overlaps } from './time.ts'

// GET /appointments?start=&end= usa o intervalo [start, end) em ISO-8601, offset −03:00.
// POST /appointments envia { start, end }. Sem end, a API assume 1 hora.
// Um 409 é conflito e o corpo traz { error }.

export type Appointment = {
  id: string
  start: string
  end: string
}

export type TimeRange = {
  start: string
  end: string
}

export type CreateAppointmentBody = {
  start: string
  end?: string
}

export type CreateAppointmentResult =
  | { ok: true; appointment: Appointment }
  | { ok: false; conflict: true; conflicts: TimeRange[]; message: string }
  | { ok: false; conflict: false; message: string }

const LOAD_ERROR = 'Não foi possível carregar os agendamentos desta semana.'
const CREATE_ERROR = 'Não foi possível criar o agendamento.'
const CONFLICT_ERROR = 'Esse horário conflita com um agendamento existente.'

/**
 * Monta o corpo do POST. Sem fim, envia só o início e a API assume 1 hora.
 */
export function createBody(start: string, end: string | null): CreateAppointmentBody {
  if (end) return { start, end }
  return { start }
}

/**
 * Busca os agendamentos que cruzam o intervalo e descarta os que ficam fora dele.
 */
export async function listAppointments(
  start: string,
  end: string,
  signal: AbortSignal,
): Promise<Appointment[]> {
  const url = `/appointments?start=${encodeURIComponent(start)}&end=${encodeURIComponent(end)}`
  const response = await fetch(url, {
    method: 'GET',
    headers: { Accept: 'application/json' },
    signal,
  })
  if (!response.ok) throw new Error(LOAD_ERROR)

  let body: unknown
  try {
    body = await response.json()
  } catch {
    throw new Error(LOAD_ERROR)
  }
  const raw = extractList(body)
  if (!raw) throw new Error(LOAD_ERROR)
  const list = raw.flatMap((item, index) => {
    const appointment = normalizeAppointment(item, index)
    return appointment ? [appointment] : []
  })
  if (raw.length > 0 && list.length === 0) throw new Error(LOAD_ERROR)
  return list.filter((item) => overlaps(item.start, item.end, start, end))
}

/**
 * Cria o agendamento. Devolve o registro criado, o conflito do 409 ou a mensagem de erro.
 */
export async function createAppointment(
  start: string,
  end: string | null,
): Promise<CreateAppointmentResult> {
  const response = await fetch('/appointments', {
    method: 'POST',
    headers: {
      Accept: 'application/json',
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(createBody(start, end)),
  })
  const body = await readBody(response)

  if (response.status === 409) {
    return {
      ok: false,
      conflict: true,
      conflicts: conflictsFromBody(body),
      message: messageFromBody(body) ?? CONFLICT_ERROR,
    }
  }

  if (!response.ok) {
    return { ok: false, conflict: false, message: messageFromBody(body) ?? CREATE_ERROR }
  }

  const appointment = normalizeAppointment(body, 0)
  if (appointment) return { ok: true, appointment }

  const effectiveEnd = end ?? oneHourLater(start)
  return {
    ok: true,
    appointment: { id: `${start}|${effectiveEnd}`, start, end: effectiveEnd },
  }
}

/**
 * Lê o corpo da resposta como JSON. Se não for JSON, devolve o texto; se vier vazio, null.
 */
async function readBody(response: Response): Promise<unknown> {
  const text = await response.text()
  if (!text) return null
  try {
    return JSON.parse(text) as unknown
  } catch {
    return text
  }
}

/**
 * Extrai a lista de agendamentos do corpo: um array direto ou o campo appointments.
 */
function extractList(body: unknown): unknown[] | null {
  if (Array.isArray(body)) return body
  if (!body || typeof body !== 'object') return null
  const value = readField(body as Record<string, unknown>, 'appointments')
  return Array.isArray(value) ? value : null
}

/**
 * Converte um item da API em agendamento, ou null se faltar início, fim ou se as datas forem inválidas.
 */
function normalizeAppointment(value: unknown, index: number): Appointment | null {
  if (!value || typeof value !== 'object' || Array.isArray(value)) return null
  const record = value as Record<string, unknown>
  const start = readText(record, 'start')
  const end = readText(record, 'end')
  if (!start || !end) return null
  if (Number.isNaN(Date.parse(start)) || Number.isNaN(Date.parse(end))) return null
  const id = readText(record, 'id') ?? `${start}|${end}|${index}`
  return { id, start, end }
}

/**
 * Procura no corpo do 409 os horários que conflitam, se a API os informar.
 */
function conflictsFromBody(body: unknown): TimeRange[] {
  if (!body || typeof body !== 'object' || Array.isArray(body)) return rangesIn(body)
  const record = body as Record<string, unknown>
  const specific = rangesIn(
    readField(record, 'conflict') ?? readField(record, 'conflicts') ?? readField(record, 'appointment'),
  )
  if (specific.length > 0) return specific
  return rangesIn(body)
}

/**
 * Coleta os intervalos { start, end } de um valor, inclusive os aninhados, sem repetir.
 */
function rangesIn(value: unknown): TimeRange[] {
  if (Array.isArray(value)) return unique(value.flatMap(rangesIn))
  if (!value || typeof value !== 'object') return []
  const record = value as Record<string, unknown>
  const start = readText(record, 'start')
  const end = readText(record, 'end')
  const own = start && end ? [{ start, end }] : []
  const nested = ['conflict', 'conflicts', 'appointment', 'appointments'].flatMap((key) =>
    rangesIn(readField(record, key)),
  )
  return unique([...own, ...nested])
}

/**
 * Remove intervalos repetidos, mantendo a primeira ocorrência.
 */
function unique(ranges: TimeRange[]): TimeRange[] {
  const seen = new Set<string>()
  return ranges.filter((range) => {
    const key = `${range.start}|${range.end}`
    if (seen.has(key)) return false
    seen.add(key)
    return true
  })
}

/**
 * Lê a mensagem de erro do corpo e a traduz para o português quando conhecida.
 */
function messageFromBody(body: unknown): string | null {
  if (typeof body === 'string' && body.trim()) return body.trim()
  if (!body || typeof body !== 'object' || Array.isArray(body)) return null
  const record = body as Record<string, unknown>
  for (const key of ['error', 'detail', 'title', 'message']) {
    const value = readText(record, key)
    if (value) return translateMessage(value)
  }
  return null
}

/**
 * Traduz as mensagens de erro conhecidas da API para o português.
 */
function translateMessage(text: string): string {
  if (text === 'An appointment already exists in that time range.') return CONFLICT_ERROR
  if (text === 'End must be after start.') return 'O fim precisa ser depois do início.'
  if (text === 'Start is required.' || text === 'Start and end are required.') return CREATE_ERROR
  return text
}

/**
 * Lê um campo pelo nome em camelCase ou PascalCase.
 */
function readField(record: Record<string, unknown>, key: string): unknown {
  if (key in record) return record[key]
  const pascal = key.charAt(0).toUpperCase() + key.slice(1)
  if (pascal in record) return record[pascal]
  return undefined
}

/**
 * Lê um campo como texto não vazio. Números viram texto; o resto vira null.
 */
function readText(record: Record<string, unknown>, key: string): string | null {
  const value = readField(record, key)
  if (typeof value === 'string' && value.trim()) return value.trim()
  if (typeof value === 'number' && Number.isFinite(value)) return String(value)
  return null
}
