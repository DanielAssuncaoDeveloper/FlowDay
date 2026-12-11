import { useCallback, useEffect, useMemo, useState } from 'react'
import { listarAgendamentos } from './agenda/api.ts'
import type { Agendamento } from './agenda/api.ts'
import {
  adicionarDias,
  diasDaSemana,
  intervaloDaSemana,
  isoNoFuso,
  nomeDoDia,
  partesNoFuso,
  rotuloDaSemana,
  rotuloDoDia,
  rotuloDoIntervalo,
  segundaDaSemana,
  sobrepoe,
  sugestaoDeInicio,
} from './agenda/tempo.ts'
import ModalAgendar from './ModalAgendar.tsx'

function chaveDoDia(dia: { ano: number; mes: number; dia: number }): string {
  return isoNoFuso(dia.ano, dia.mes, dia.dia)
}

export default function TelaSemana() {
  const [segundaIso, setSegundaIso] = useState(() => {
    const segunda = segundaDaSemana(new Date())
    return isoNoFuso(segunda.ano, segunda.mes, segunda.dia)
  })
  const [geracao, setGeracao] = useState(0)
  const [agendamentos, setAgendamentos] = useState<Agendamento[]>([])
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)
  const [modalAberto, setModalAberto] = useState(false)
  const [sugestaoInicio, setSugestaoInicio] = useState(() => sugestaoDeInicio(segundaDaSemana(new Date())))
  const [hoje, setHoje] = useState(() => partesNoFuso(new Date()))

  const segunda = useMemo(() => partesNoFuso(new Date(segundaIso)), [segundaIso])
  const dias = useMemo(() => diasDaSemana(segunda), [segunda])
  const intervalo = useMemo(() => intervaloDaSemana(segunda), [segunda])

  const fecharModal = useCallback(() => setModalAberto(false), [])

  useEffect(() => {
    const controle = new AbortController()
    listarAgendamentos(intervalo.inicio, intervalo.fim, controle.signal)
      .then((lista) => {
        if (controle.signal.aborted) return
        setAgendamentos(lista)
        setCarregando(false)
      })
      .catch((falha: unknown) => {
        if (controle.signal.aborted || (falha instanceof DOMException && falha.name === 'AbortError')) {
          return
        }
        setAgendamentos([])
        setErro(
          falha instanceof Error
            ? falha.message
            : 'Não foi possível carregar os agendamentos desta semana.',
        )
        setCarregando(false)
      })
    return () => controle.abort()
  }, [intervalo.inicio, intervalo.fim, geracao])

  function irParaSemana(quantidade: number) {
    setCarregando(true)
    setErro(null)
    setHoje(partesNoFuso(new Date()))
    const destino = adicionarDias(segunda, quantidade * 7)
    setSegundaIso(isoNoFuso(destino.ano, destino.mes, destino.dia))
  }

  function abrirModal() {
    setSugestaoInicio(sugestaoDeInicio(segunda))
    setModalAberto(true)
  }

  function aoCriar(agendamento: Agendamento) {
    setModalAberto(false)
    setCarregando(true)
    setErro(null)
    const segundaDoAgendamento = segundaDaSemana(new Date(agendamento.inicio))
    const iso = isoNoFuso(
      segundaDoAgendamento.ano,
      segundaDoAgendamento.mes,
      segundaDoAgendamento.dia,
    )
    if (iso === segundaIso) setGeracao((valor) => valor + 1)
    else setSegundaIso(iso)
  }

  return (
    <main className="tela">
      <header className="topo">
        <div>
          <p className="marca">FlowDay</p>
          <h1>Agenda da semana</h1>
        </div>
        <button type="button" className="primario" onClick={abrirModal}>
          Agendar
        </button>
      </header>

      <div className="navegacao">
        <button type="button" className="seta" onClick={() => irParaSemana(-1)} aria-label="Semana anterior">
          ‹
        </button>
        <h2 className="periodo">{rotuloDaSemana(segunda)}</h2>
        <button type="button" className="seta" onClick={() => irParaSemana(1)} aria-label="Próxima semana">
          ›
        </button>
      </div>

      {(carregando || erro) && (
        <p className={erro && !carregando ? 'status status--erro' : 'status'} role="status">
          {carregando ? 'Carregando os agendamentos da semana…' : erro}
        </p>
      )}

      <section className="grade" aria-busy={carregando} aria-label="Semana visível">
        {dias.map((dia) => {
          const limiteInicio = chaveDoDia(dia)
          const proximo = adicionarDias(dia, 1)
          const limiteFim = chaveDoDia(proximo)
          const doDia = agendamentos
            .filter((item) => sobrepoe(item.inicio, item.fim, limiteInicio, limiteFim))
            .sort((a, b) => Date.parse(a.inicio) - Date.parse(b.inicio))
          const ehHoje =
            dia.ano === hoje.ano && dia.mes === hoje.mes && dia.dia === hoje.dia
          return (
            <article
              key={limiteInicio}
              className={ehHoje ? 'dia dia--hoje' : 'dia'}
              aria-current={ehHoje ? 'date' : undefined}
            >
              <header>
                <span className="nome">{nomeDoDia(dia)}</span>
                <span className="data">{rotuloDoDia(dia)}</span>
              </header>
              {doDia.length === 0 ? (
                <p className="livre">{carregando ? '…' : 'Livre'}</p>
              ) : (
                <ul className="blocos">
                  {doDia.map((item) => (
                    <li key={item.id}>
                      <time dateTime={item.inicio}>{rotuloDoIntervalo(item.inicio, item.fim)}</time>
                    </li>
                  ))}
                </ul>
              )}
            </article>
          )
        })}
      </section>

      {modalAberto && (
        <ModalAgendar sugestaoInicio={sugestaoInicio} aoFechar={fecharModal} aoCriar={aoCriar} />
      )}
    </main>
  )
}
