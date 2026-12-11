import { useEffect, useId, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { createAppointment } from './agenda/api.ts'
import type { Appointment, TimeRange } from './agenda/api.ts'
import { isoFromInput, rangeLabel } from './agenda/time.ts'

type Props = {
  suggestedStart: string
  onClose: () => void
  onCreated: (appointment: Appointment) => void
}

/**
 * Modal com início e fim para criar um agendamento. Mostra o conflito quando a API responde 409.
 */
export default function AppointmentModal({ suggestedStart, onClose, onCreated }: Props) {
  const titleId = useId()
  const startRef = useRef<HTMLInputElement>(null)
  const [start, setStart] = useState(suggestedStart)
  const [end, setEnd] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [conflicts, setConflicts] = useState<TimeRange[]>([])

  useEffect(() => {
    startRef.current?.focus()
  }, [])

  useEffect(() => {
    /**
     * Fecha o modal com Esc, exceto durante o envio.
     */
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && !submitting) onClose()
    }
    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [onClose, submitting])

  /**
   * Mostra uma mensagem de erro e limpa a lista de conflitos.
   */
  function showError(message: string | null) {
    setError(message)
    setConflicts([])
  }

  /**
   * Valida os campos, envia o POST e trata sucesso, conflito ou erro.
   */
  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const startIso = isoFromInput(start)
    if (!startIso) {
      showError('Informe um início válido.')
      return
    }
    const endIso = end.trim() ? isoFromInput(end) : null
    if (end.trim() && !endIso) {
      showError('Informe um fim válido.')
      return
    }
    if (endIso && Date.parse(endIso) <= Date.parse(startIso)) {
      showError('O fim precisa ser depois do início.')
      return
    }

    setSubmitting(true)
    showError(null)
    try {
      const result = await createAppointment(startIso, endIso)
      if (result.ok) {
        onCreated(result.appointment)
        return
      }
      setError(result.message)
      if (result.conflict) setConflicts(result.conflicts)
    } catch {
      showError('Não foi possível criar o agendamento.')
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="backdrop" onMouseDown={submitting ? undefined : onClose}>
      <div
        className="dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        onMouseDown={(event) => event.stopPropagation()}
      >
        <p className="eyebrow">FlowDay</p>
        <h2 id={titleId}>Novo agendamento</h2>
        <form onSubmit={handleSubmit}>
          <label htmlFor="start">Início</label>
          <input
            ref={startRef}
            id="start"
            type="datetime-local"
            required
            value={start}
            disabled={submitting}
            onChange={(event) => {
              setStart(event.target.value)
              showError(null)
            }}
          />

          <label htmlFor="end">
            Fim <span className="optional">opcional</span>
          </label>
          <input
            id="end"
            type="datetime-local"
            value={end}
            disabled={submitting}
            onChange={(event) => {
              setEnd(event.target.value)
              showError(null)
            }}
          />
          <p className="hint">Sem fim, o agendamento dura 1 hora.</p>

          {error && (
            <div className="conflict" role="alert">
              <p>{error}</p>
              {conflicts.length > 0 && (
                <ul>
                  {conflicts.map((range) => (
                    <li key={`${range.start}|${range.end}`}>{rangeLabel(range.start, range.end)}</li>
                  ))}
                </ul>
              )}
            </div>
          )}

          <div className="actions">
            <button type="button" className="secondary" onClick={onClose} disabled={submitting}>
              Fechar
            </button>
            <button type="submit" className="primary" disabled={submitting}>
              {submitting ? 'Agendando…' : 'Agendar'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
