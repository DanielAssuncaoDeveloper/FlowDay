export const TIME_ZONE = 'America/Sao_Paulo'
export const OFFSET = '-03:00'

const WEEKDAY_INDEX: Record<string, number> = {
  Sun: 0,
  Mon: 1,
  Tue: 2,
  Wed: 3,
  Thu: 4,
  Fri: 5,
  Sat: 6,
}

export const DAY_NAMES = [
  'Domingo',
  'Segunda',
  'Terça',
  'Quarta',
  'Quinta',
  'Sexta',
  'Sábado',
] as const

const MONTHS = [
  'janeiro',
  'fevereiro',
  'março',
  'abril',
  'maio',
  'junho',
  'julho',
  'agosto',
  'setembro',
  'outubro',
  'novembro',
  'dezembro',
]

const SHORT_MONTHS = [
  'jan',
  'fev',
  'mar',
  'abr',
  'mai',
  'jun',
  'jul',
  'ago',
  'set',
  'out',
  'nov',
  'dez',
]

const MINUTES_PER_DAY = 24 * 60

export type CivilDay = {
  year: number
  month: number
  day: number
}

export type CivilInstant = CivilDay & {
  hour: number
  minute: number
  weekday: number
}

export type Segment = {
  start: number
  end: number
}

/**
 * Decompõe um instante em ano, mês, dia, hora, minuto e dia da semana no fuso de São Paulo.
 */
export function partsInTimeZone(instant: Date): CivilInstant {
  const formatter = new Intl.DateTimeFormat('en-US', {
    timeZone: TIME_ZONE,
    weekday: 'short',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  })
  const parts = Object.fromEntries(
    formatter.formatToParts(instant).map((part) => [part.type, part.value]),
  )
  const weekday = WEEKDAY_INDEX[parts.weekday ?? '']
  if (weekday === undefined) {
    throw new Error(`Unknown weekday: ${parts.weekday}`)
  }
  const hour = Number(parts.hour) === 24 ? 0 : Number(parts.hour)
  return {
    year: Number(parts.year),
    month: Number(parts.month),
    day: Number(parts.day),
    hour,
    minute: Number(parts.minute),
    weekday,
  }
}

/**
 * Completa o número com zero à esquerda até dois dígitos.
 */
function pad2(value: number): string {
  return String(value).padStart(2, '0')
}

/**
 * Completa o número com zeros à esquerda até quatro dígitos.
 */
function pad4(value: number): string {
  return String(value).padStart(4, '0')
}

/**
 * Monta a data e hora em ISO-8601 com o offset −03:00.
 */
export function isoInTimeZone(
  year: number,
  month: number,
  day: number,
  hour = 0,
  minute = 0,
): string {
  return `${pad4(year)}-${pad2(month)}-${pad2(day)}T${pad2(hour)}:${pad2(minute)}:00${OFFSET}`
}

/**
 * Avança ou recua o dia civil pela quantidade de dias informada.
 */
export function addDays(day: CivilDay, amount: number): CivilDay {
  const instant = new Date(isoInTimeZone(day.year, day.month, day.day))
  const next = new Date(instant.getTime() + amount * 24 * 60 * 60 * 1000)
  const parts = partsInTimeZone(next)
  return { year: parts.year, month: parts.month, day: parts.day }
}

/**
 * Compara dois dias civis. Negativo se o primeiro vem antes, zero se são iguais.
 */
export function compareDays(a: CivilDay, b: CivilDay): number {
  if (a.year !== b.year) return a.year - b.year
  if (a.month !== b.month) return a.month - b.month
  return a.day - b.day
}

/**
 * Devolve a segunda-feira da semana que contém o instante, no fuso de São Paulo.
 */
export function mondayOfWeek(reference: Date): CivilDay {
  const parts = partsInTimeZone(reference)
  const distance = (parts.weekday + 6) % 7
  return addDays(parts, -distance)
}

/**
 * Lista os sete dias da semana, de segunda a domingo.
 */
export function daysOfWeek(monday: CivilDay): CivilDay[] {
  return Array.from({ length: 7 }, (_, index) => addDays(monday, index))
}

/**
 * Devolve o intervalo da semana: da segunda 00:00 até a próxima segunda 00:00, no offset −03:00.
 */
export function weekRange(monday: CivilDay): { start: string; end: string } {
  const nextMonday = addDays(monday, 7)
  return {
    start: isoInTimeZone(monday.year, monday.month, monday.day),
    end: isoInTimeZone(nextMonday.year, nextMonday.month, nextMonday.day),
  }
}

/**
 * Diz se dois intervalos se cruzam. Intervalos que só se encostam na borda não se cruzam.
 */
export function overlaps(start: string, end: string, rangeStart: string, rangeEnd: string): boolean {
  const a0 = Date.parse(start)
  const a1 = Date.parse(end)
  const b0 = Date.parse(rangeStart)
  const b1 = Date.parse(rangeEnd)
  if ([a0, a1, b0, b1].some((value) => Number.isNaN(value))) return false
  return a0 < b1 && a1 > b0
}

/**
 * Devolve o nome do dia da semana em português.
 */
export function dayName(day: CivilDay): string {
  return DAY_NAMES[partsInTimeZone(new Date(isoInTimeZone(day.year, day.month, day.day))).weekday]
}

/**
 * Diz se os dois valores caem no mesmo dia civil.
 */
export function isSameDay(a: CivilDay, b: CivilDay): boolean {
  return a.year === b.year && a.month === b.month && a.day === b.day
}

/**
 * Escreve o período da semana por extenso, como "7 a 13 de dezembro de 2026".
 */
export function weekLabel(monday: CivilDay): string {
  const sunday = addDays(monday, 6)
  if (monday.year === sunday.year && monday.month === sunday.month) {
    return `${monday.day} a ${sunday.day} de ${MONTHS[monday.month - 1]} de ${monday.year}`
  }
  if (monday.year === sunday.year) {
    return `${monday.day} de ${MONTHS[monday.month - 1]} a ${sunday.day} de ${MONTHS[sunday.month - 1]} de ${monday.year}`
  }
  return `${monday.day} de ${MONTHS[monday.month - 1]} de ${monday.year} a ${sunday.day} de ${MONTHS[sunday.month - 1]} de ${sunday.year}`
}

/**
 * Devolve a abreviação do mês do dia, como "dez".
 */
export function shortMonthLabel(day: CivilDay): string {
  return SHORT_MONTHS[day.month - 1]
}

/**
 * Formata a hora de um instante como "HH:mm" no fuso de São Paulo.
 */
export function formatTime(iso: string): string {
  return new Intl.DateTimeFormat('pt-BR', {
    timeZone: TIME_ZONE,
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  }).format(new Date(iso))
}

/**
 * Escreve o intervalo como "10:00 – 11:00". Se passa de um dia, inclui as datas.
 */
export function rangeLabel(start: string, end: string): string {
  const a = partsInTimeZone(new Date(start))
  const b = partsInTimeZone(new Date(end))
  const startTime = formatTime(start)
  const endTime = formatTime(end)
  if (isSameDay(a, b)) return `${startTime} – ${endTime}`
  return `${pad2(a.day)}/${pad2(a.month)} ${startTime} – ${pad2(b.day)}/${pad2(b.month)} ${endTime}`
}

/**
 * Converte o valor de um campo datetime-local em ISO-8601 com offset −03:00, ou null se for inválido.
 */
export function isoFromInput(value: string): string | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})$/.exec(value.trim())
  if (!match) return null
  const iso = `${match[1]}-${match[2]}-${match[3]}T${match[4]}:${match[5]}:00${OFFSET}`
  if (Number.isNaN(Date.parse(iso))) return null
  return iso
}

/**
 * Monta o valor de um campo datetime-local para o dia e a hora informados.
 */
export function inputValueForDay(day: CivilDay, hour: number, minute: number): string {
  return `${pad4(day.year)}-${pad2(day.month)}-${pad2(day.day)}T${pad2(hour)}:${pad2(minute)}`
}

/**
 * Sugere o início do novo agendamento: a próxima hora cheia se a semana é a atual, senão segunda às 09h.
 */
export function suggestedStart(monday: CivilDay, now = new Date()): string {
  const today = partsInTimeZone(now)
  const todayDay = { year: today.year, month: today.month, day: today.day }
  const afterWeek = addDays(monday, 7)
  const isThisWeek = compareDays(todayDay, monday) >= 0 && compareDays(todayDay, afterWeek) < 0
  if (!isThisWeek) return inputValueForDay(monday, 9, 0)

  let hour = today.minute === 0 ? today.hour : today.hour + 1
  let day = todayDay
  if (hour >= 24) {
    hour = 0
    day = addDays(todayDay, 1)
  }
  return inputValueForDay(day, hour, 0)
}

/**
 * Converte o intervalo em minutos desde a meia-noite do dia, recortado entre 0 e 24h.
 */
export function segmentInDay(start: string, end: string, dayStart: string): Segment {
  const base = Date.parse(dayStart)
  const a = Math.round((Date.parse(start) - base) / 60000)
  const b = Math.round((Date.parse(end) - base) / 60000)
  return { start: Math.max(0, a), end: Math.min(MINUTES_PER_DAY, b) }
}

/**
 * Calcula a faixa de horas visível: 07h às 21h, esticada até a hora cheia dos segmentos que saem dela.
 */
export function visibleRange(segments: Segment[], defaultStart = 7 * 60, defaultEnd = 21 * 60): Segment {
  let start = defaultStart
  let end = defaultEnd
  for (const segment of segments) {
    start = Math.min(start, Math.floor(segment.start / 60) * 60)
    end = Math.max(end, Math.ceil(segment.end / 60) * 60)
  }
  return { start, end }
}

/**
 * Escreve a duração como "30 min", "1h" ou "2h30".
 */
export function durationLabel(minutes: number): string {
  const hours = Math.floor(minutes / 60)
  const rest = minutes % 60
  if (hours === 0) return `${rest} min`
  if (rest === 0) return `${hours}h`
  return `${hours}h${pad2(rest)}`
}

/**
 * Escreve a hora cheia dos minutos informados, como "07h".
 */
export function hourLabel(minutes: number): string {
  return `${pad2(Math.floor(minutes / 60))}h`
}

/**
 * Devolve o instante uma hora depois do início.
 */
export function oneHourLater(start: string): string {
  return new Date(Date.parse(start) + 60 * 60 * 1000).toISOString()
}
