import { useEffect, useId, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { criarAgendamento } from './agenda/api.ts'
import type { Agendamento, Intervalo } from './agenda/api.ts'
import { isoDoCampo, rotuloDoIntervalo } from './agenda/tempo.ts'

type Props = {
  sugestaoInicio: string
  aoFechar: () => void
  aoCriar: (agendamento: Agendamento) => void
}

export default function ModalAgendar({ sugestaoInicio, aoFechar, aoCriar }: Props) {
  const tituloId = useId()
  const inicioRef = useRef<HTMLInputElement>(null)
  const [inicio, setInicio] = useState(sugestaoInicio)
  const [fim, setFim] = useState('')
  const [enviando, setEnviando] = useState(false)
  const [erro, setErro] = useState<string | null>(null)
  const [conflitos, setConflitos] = useState<Intervalo[]>([])

  useEffect(() => {
    inicioRef.current?.focus()
  }, [])

  useEffect(() => {
    function aoTeclar(evento: KeyboardEvent) {
      if (evento.key === 'Escape' && !enviando) aoFechar()
    }
    window.addEventListener('keydown', aoTeclar)
    return () => window.removeEventListener('keydown', aoTeclar)
  }, [aoFechar, enviando])

  function limparAviso() {
    setErro(null)
    setConflitos([])
  }

  async function aoEnviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    const inicioIso = isoDoCampo(inicio)
    if (!inicioIso) {
      setErro('Informe um início válido.')
      setConflitos([])
      return
    }
    const fimIso = fim.trim() ? isoDoCampo(fim) : null
    if (fim.trim() && !fimIso) {
      setErro('Informe um fim válido.')
      setConflitos([])
      return
    }
    if (fimIso && Date.parse(fimIso) <= Date.parse(inicioIso)) {
      setErro('O fim precisa ser depois do início.')
      setConflitos([])
      return
    }

    setEnviando(true)
    setErro(null)
    setConflitos([])
    try {
      const resultado = await criarAgendamento(inicioIso, fimIso)
      if (resultado.ok) {
        aoCriar(resultado.agendamento)
        return
      }
      setErro(resultado.mensagem)
      if (resultado.conflito) setConflitos(resultado.conflitos)
    } catch {
      setErro('Não foi possível criar o agendamento.')
    } finally {
      setEnviando(false)
    }
  }

  return (
    <div className="cortina" onMouseDown={enviando ? undefined : aoFechar}>
      <div
        className="dialogo"
        role="dialog"
        aria-modal="true"
        aria-labelledby={tituloId}
        onMouseDown={(evento) => evento.stopPropagation()}
      >
        <p className="sobretitulo">FlowDay</p>
        <h2 id={tituloId}>Novo agendamento</h2>
        <form onSubmit={aoEnviar}>
          <label htmlFor="inicio">Início</label>
          <input
            ref={inicioRef}
            id="inicio"
            type="datetime-local"
            required
            value={inicio}
            disabled={enviando}
            onChange={(evento) => {
              setInicio(evento.target.value)
              limparAviso()
            }}
          />

          <label htmlFor="fim">
            Fim <span className="opcional">opcional</span>
          </label>
          <input
            id="fim"
            type="datetime-local"
            value={fim}
            disabled={enviando}
            onChange={(evento) => {
              setFim(evento.target.value)
              limparAviso()
            }}
          />
          <p className="ajuda">Sem fim, o agendamento dura 1 hora.</p>

          {erro && (
            <div className="conflito" role="alert">
              <p>{erro}</p>
              {conflitos.length > 0 && (
                <ul>
                  {conflitos.map((intervalo) => (
                    <li key={`${intervalo.inicio}|${intervalo.fim}`}>
                      {rotuloDoIntervalo(intervalo.inicio, intervalo.fim)}
                    </li>
                  ))}
                </ul>
              )}
            </div>
          )}

          <div className="acoes">
            <button type="button" className="secundario" onClick={aoFechar} disabled={enviando}>
              Fechar
            </button>
            <button type="submit" className="primario" disabled={enviando}>
              {enviando ? 'Agendando…' : 'Agendar'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
