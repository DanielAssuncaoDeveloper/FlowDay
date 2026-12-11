import { useCallback, useEffect, useMemo, useState } from 'react'
import type { CSSProperties } from 'react'
import { listAppointments } from './agenda/api.ts'
import type { Appointment } from './agenda/api.ts'
import {
  addDays,
  dayName,
  daysOfWeek,
  durationLabel,
  hourLabel,
  isSameDay,
  isoInTimeZone,
  mondayOfWeek,
  overlaps,
  partsInTimeZone,
  rangeLabel,
  segmentInDay,
  shortMonthLabel,
  suggestedStart,
  visibleRange,
  weekLabel,
  weekRange,
} from './agenda/time.ts'
import type { CivilDay, Segment } from './agenda/time.ts'
import AppointmentModal from './AppointmentModal.tsx'

type CssVars = CSSProperties & Record<`--${string}`, string | number>

type DayItem = {
  appointment: Appointment
  segment: Segment
  totalMinutes: number
}

type DayColumn = {
  day: CivilDay
  dayStart: string
  items: DayItem[]
}

/**
 * Devolve o início do dia, meia-noite no offset −03:00, que também serve de chave da coluna.
 */
function dayKey(day: CivilDay): string {
  return isoInTimeZone(day.year, day.month, day.day)
}

/**
 * Ícone de seta para trocar a semana.
 */
function Chevron({ direction }: { direction: 'left' | 'right' }) {
  return (
    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" aria-hidden="true">
      <path
        d={direction === 'left' ? 'M14.5 6 8.5 12l6 6' : 'M9.5 6l6 6-6 6'}
        stroke="currentColor"
        strokeWidth="1.8"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  )
}

/**
 * Tela da semana: de segunda a domingo, com os agendamentos da semana visível numa linha do tempo.
 */
export default function WeekView() {
  const [mondayIso, setMondayIso] = useState(() => {
    const monday = mondayOfWeek(new Date())
    return isoInTimeZone(monday.year, monday.month, monday.day)
  })
  const [reloadCount, setReloadCount] = useState(0)
  const [appointments, setAppointments] = useState<Appointment[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [modalOpen, setModalOpen] = useState(false)
  const [modalStart, setModalStart] = useState(() => suggestedStart(mondayOfWeek(new Date())))
  const [now, setNow] = useState(() => Date.now())

  const monday = useMemo(() => partsInTimeZone(new Date(mondayIso)), [mondayIso])
  const days = useMemo(() => daysOfWeek(monday), [monday])
  const range = useMemo(() => weekRange(monday), [monday])
  const today = useMemo(() => partsInTimeZone(new Date(now)), [now])

  const columns = useMemo<DayColumn[]>(
    () =>
      days.map((day) => {
        const dayStart = dayKey(day)
        const dayEnd = dayKey(addDays(day, 1))
        const items = appointments
          .filter((item) => overlaps(item.start, item.end, dayStart, dayEnd))
          .sort((a, b) => Date.parse(a.start) - Date.parse(b.start))
          .map((appointment) => ({
            appointment,
            segment: segmentInDay(appointment.start, appointment.end, dayStart),
            totalMinutes: Math.round((Date.parse(appointment.end) - Date.parse(appointment.start)) / 60000),
          }))
        return { day, dayStart, items }
      }),
    [days, appointments],
  )

  const visible = useMemo(
    () => visibleRange(columns.flatMap((column) => column.items.map((item) => item.segment))),
    [columns],
  )
  const visibleMinutes = visible.end - visible.start
  const hourMarks = useMemo(() => {
    const marks: number[] = []
    for (let minute = visible.start; minute < visible.end; minute += 60) marks.push(minute)
    return marks
  }, [visible])

  const busyMinutes = columns.reduce(
    (total, column) =>
      total + column.items.reduce((sum, item) => sum + (item.segment.end - item.segment.start), 0),
    0,
  )

  const closeModal = useCallback(() => setModalOpen(false), [])

  useEffect(() => {
    const clock = window.setInterval(() => setNow(Date.now()), 60_000)
    return () => window.clearInterval(clock)
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    listAppointments(range.start, range.end, controller.signal)
      .then((list) => {
        if (controller.signal.aborted) return
        setAppointments(list)
        setLoading(false)
      })
      .catch((failure: unknown) => {
        if (controller.signal.aborted || (failure instanceof DOMException && failure.name === 'AbortError')) {
          return
        }
        setAppointments([])
        setError(
          failure instanceof Error ? failure.message : 'Não foi possível carregar os agendamentos desta semana.',
        )
        setLoading(false)
      })
    return () => controller.abort()
  }, [range.start, range.end, reloadCount])

  /**
   * Troca a semana visível pela quantidade de semanas informada e dispara a nova busca.
   */
  function goToWeek(offset: number) {
    setLoading(true)
    setError(null)
    setNow(Date.now())
    const target = addDays(monday, offset * 7)
    setMondayIso(isoInTimeZone(target.year, target.month, target.day))
  }

  /**
   * Abre o modal com o início sugerido para a semana visível.
   */
  function openModal() {
    setModalStart(suggestedStart(monday))
    setModalOpen(true)
  }

  /**
   * Fecha o modal e mostra a semana do agendamento criado, buscando de novo.
   */
  function handleCreated(appointment: Appointment) {
    setModalOpen(false)
    setLoading(true)
    setError(null)
    const createdMonday = mondayOfWeek(new Date(appointment.start))
    const iso = isoInTimeZone(createdMonday.year, createdMonday.month, createdMonday.day)
    if (iso === mondayIso) setReloadCount((count) => count + 1)
    else setMondayIso(iso)
  }

  const summary = loading
    ? 'Carregando a semana…'
    : error
      ? 'Agenda indisponível no momento'
      : appointments.length === 0
        ? 'Nenhum horário ocupado'
        : `${appointments.length} ${appointments.length === 1 ? 'agendamento' : 'agendamentos'} · ${durationLabel(busyMinutes)} ocupadas`

  const gridStyle: CssVars = { '--hours': visibleMinutes / 60 }

  return (
    <main className="page">
      <header className="topbar">
        <p className="brand">
          FlowDay<span>agenda</span>
        </p>
        <button type="button" className="primary" onClick={openModal}>
          Agendar
        </button>
      </header>

      <section className="week-header">
        <div>
          <p className="eyebrow">Semana</p>
          <h1 className="week-title">{weekLabel(monday)}</h1>
          <p className="summary" role="status">
            {summary}
          </p>
        </div>
        <div className="week-nav" role="group" aria-label="Trocar semana">
          <button type="button" className="arrow" onClick={() => goToWeek(-1)} aria-label="Semana anterior">
            <Chevron direction="left" />
          </button>
          <button type="button" className="arrow" onClick={() => goToWeek(1)} aria-label="Próxima semana">
            <Chevron direction="right" />
          </button>
        </div>
      </section>

      {error && !loading && (
        <p className="alert" role="alert">
          {error}
        </p>
      )}

      <section
        className={loading ? 'grid grid--loading' : 'grid'}
        style={gridStyle}
        aria-busy={loading}
        aria-label="Semana visível"
      >
        <div className="ruler" aria-hidden="true">
          <div className="ruler-top" />
          <div className="ruler-hours">
            {hourMarks.map((minute) => (
              <span key={minute} style={{ '--offset': (minute - visible.start) / visibleMinutes } as CssVars}>
                {hourLabel(minute)}
              </span>
            ))}
          </div>
        </div>

        {columns.map(({ day, dayStart, items }) => {
          const isToday = isSameDay(day, today)
          const nowMinute = Math.round((now - Date.parse(dayStart)) / 60000)
          const showNow = isToday && nowMinute >= visible.start && nowMinute <= visible.end
          return (
            <article
              key={dayStart}
              className={isToday ? 'day day--today' : 'day'}
              aria-current={isToday ? 'date' : undefined}
            >
              <header className="day-header">
                <span className="day-name">{dayName(day)}</span>
                <span className="day-number">{day.day}</span>
                <span className="day-month">{shortMonthLabel(day)}</span>
                {isToday && <span className="today-badge">hoje</span>}
              </header>

              <ol className="track" aria-label={`Agendamentos de ${dayName(day)}`}>
                {items.map(({ appointment, segment, totalMinutes }) => {
                  const style: CssVars = {
                    '--offset': (segment.start - visible.start) / visibleMinutes,
                    '--size': (segment.end - segment.start) / visibleMinutes,
                  }
                  const isShort = segment.end - segment.start < 75
                  return (
                    <li key={appointment.id} className={isShort ? 'block block--short' : 'block'} style={style}>
                      <time dateTime={appointment.start}>{rangeLabel(appointment.start, appointment.end)}</time>
                      <span className="duration">{durationLabel(totalMinutes)}</span>
                    </li>
                  )
                })}
                {showNow && (
                  <li
                    className="now-line"
                    aria-hidden="true"
                    style={{ '--offset': (nowMinute - visible.start) / visibleMinutes } as CssVars}
                  />
                )}
              </ol>

              <div className="scale" aria-hidden="true">
                <span>{hourLabel(visible.start)}</span>
                <span>{hourLabel(visible.end)}</span>
              </div>

              <ul className="legend" aria-hidden="true">
                {items.length === 0 ? (
                  <li className="legend-free">{loading ? '…' : 'Livre'}</li>
                ) : (
                  items.map(({ appointment, totalMinutes }) => (
                    <li key={appointment.id}>
                      <span>{rangeLabel(appointment.start, appointment.end)}</span>
                      <span className="duration">{durationLabel(totalMinutes)}</span>
                    </li>
                  ))
                )}
              </ul>

              {items.length === 0 && !loading && <p className="free">Livre</p>}
            </article>
          )
        })}
      </section>

      {modalOpen && (
        <AppointmentModal suggestedStart={modalStart} onClose={closeModal} onCreated={handleCreated} />
      )}
    </main>
  )
}
