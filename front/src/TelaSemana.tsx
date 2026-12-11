import { useCallback, useEffect, useMemo, useState } from 'react'
import type { CSSProperties } from 'react'
import { listarAgendamentos } from './agenda/api.ts'
import type { Agendamento } from './agenda/api.ts'
import {
  adicionarDias,
  diasDaSemana,
  faixaVisivel,
  intervaloDaSemana,
  isoNoFuso,
  mesmoDia,
  nomeDoDia,
  partesNoFuso,
  rotuloDaSemana,
  rotuloDoDia,
  rotuloDoIntervalo,
  rotuloDuracao,
  rotuloHora,
  segmentoNoDia,
  segundaDaSemana,
  sobrepoe,
  sugestaoDeInicio,
} from './agenda/tempo.ts'
import type { DiaCivil, Segmento } from './agenda/tempo.ts'
import ModalAgendar from './ModalAgendar.tsx'

type Estilo = CSSProperties & Record<`--${string}`, string | number>

type ItemDoDia = {
  agendamento: Agendamento
  segmento: Segmento
  duracaoTotal: number
}

type Coluna = {
  dia: DiaCivil
  inicioDoDia: string
  itens: ItemDoDia[]
}

function chaveDoDia(dia: DiaCivil): string {
  return isoNoFuso(dia.ano, dia.mes, dia.dia)
}

function Seta({ direcao }: { direcao: 'esquerda' | 'direita' }) {
  return (
    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" aria-hidden="true">
      <path
        d={direcao === 'esquerda' ? 'M14.5 6 8.5 12l6 6' : 'M9.5 6l6 6-6 6'}
        stroke="currentColor"
        strokeWidth="1.8"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  )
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
  const [agora, setAgora] = useState(() => Date.now())

  const segunda = useMemo(() => partesNoFuso(new Date(segundaIso)), [segundaIso])
  const dias = useMemo(() => diasDaSemana(segunda), [segunda])
  const intervalo = useMemo(() => intervaloDaSemana(segunda), [segunda])
  const hoje = useMemo(() => partesNoFuso(new Date(agora)), [agora])

  const colunas = useMemo<Coluna[]>(
    () =>
      dias.map((dia) => {
        const inicioDoDia = chaveDoDia(dia)
        const fimDoDia = chaveDoDia(adicionarDias(dia, 1))
        const itens = agendamentos
          .filter((item) => sobrepoe(item.inicio, item.fim, inicioDoDia, fimDoDia))
          .sort((a, b) => Date.parse(a.inicio) - Date.parse(b.inicio))
          .map((agendamento) => ({
            agendamento,
            segmento: segmentoNoDia(agendamento.inicio, agendamento.fim, inicioDoDia),
            duracaoTotal: Math.round(
              (Date.parse(agendamento.fim) - Date.parse(agendamento.inicio)) / 60000,
            ),
          }))
        return { dia, inicioDoDia, itens }
      }),
    [dias, agendamentos],
  )

  const faixa = useMemo(
    () => faixaVisivel(colunas.flatMap((coluna) => coluna.itens.map((item) => item.segmento))),
    [colunas],
  )
  const minutosVisiveis = faixa.fim - faixa.inicio
  const horas = useMemo(() => {
    const lista: number[] = []
    for (let minuto = faixa.inicio; minuto < faixa.fim; minuto += 60) lista.push(minuto)
    return lista
  }, [faixa])

  const ocupado = colunas.reduce(
    (total, coluna) =>
      total + coluna.itens.reduce((soma, item) => soma + (item.segmento.fim - item.segmento.inicio), 0),
    0,
  )

  const fecharModal = useCallback(() => setModalAberto(false), [])

  useEffect(() => {
    const relogio = window.setInterval(() => setAgora(Date.now()), 60_000)
    return () => window.clearInterval(relogio)
  }, [])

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
    setAgora(Date.now())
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

  const resumo = carregando
    ? 'Carregando a semana…'
    : erro
      ? 'Agenda indisponível no momento'
      : agendamentos.length === 0
      ? 'Nenhum horário ocupado'
      : `${agendamentos.length} ${agendamentos.length === 1 ? 'agendamento' : 'agendamentos'} · ${rotuloDuracao(ocupado)} ocupadas`

  const estiloGrade: Estilo = { '--horas': minutosVisiveis / 60 }

  return (
    <main className="tela">
      <header className="topo">
        <p className="marca">
          FlowDay<span>agenda</span>
        </p>
        <button type="button" className="primario" onClick={abrirModal}>
          Agendar
        </button>
      </header>

      <section className="cabecalho-semana">
        <div>
          <p className="sobretitulo">Semana</p>
          <h1 className="periodo">{rotuloDaSemana(segunda)}</h1>
          <p className="resumo" role="status">
            {resumo}
          </p>
        </div>
        <div className="navegacao" role="group" aria-label="Trocar semana">
          <button type="button" className="seta" onClick={() => irParaSemana(-1)} aria-label="Semana anterior">
            <Seta direcao="esquerda" />
          </button>
          <button type="button" className="seta" onClick={() => irParaSemana(1)} aria-label="Próxima semana">
            <Seta direcao="direita" />
          </button>
        </div>
      </section>

      {erro && !carregando && (
        <p className="aviso" role="alert">
          {erro}
        </p>
      )}

      <section
        className={carregando ? 'grade grade--carregando' : 'grade'}
        style={estiloGrade}
        aria-busy={carregando}
        aria-label="Semana visível"
      >
        <div className="regua" aria-hidden="true">
          <div className="regua-topo" />
          <div className="regua-horas">
            {horas.map((minuto) => (
              <span key={minuto} style={{ '--a': (minuto - faixa.inicio) / minutosVisiveis } as Estilo}>
                {rotuloHora(minuto)}
              </span>
            ))}
          </div>
        </div>

        {colunas.map(({ dia, inicioDoDia, itens }) => {
          const ehHoje = mesmoDia(dia, hoje)
          const minutoAgora = Math.round((agora - Date.parse(inicioDoDia)) / 60000)
          const mostraAgora = ehHoje && minutoAgora >= faixa.inicio && minutoAgora <= faixa.fim
          return (
            <article
              key={inicioDoDia}
              className={ehHoje ? 'dia dia--hoje' : 'dia'}
              aria-current={ehHoje ? 'date' : undefined}
            >
              <header className="dia-topo">
                <span className="nome">{nomeDoDia(dia)}</span>
                <span className="numero">{dia.dia}</span>
                <span className="mes">{rotuloDoDia(dia).split(' ')[1]}</span>
                {ehHoje && <span className="selo">hoje</span>}
              </header>

              <ol className="trilho" aria-label={`Agendamentos de ${nomeDoDia(dia)}`}>
                {itens.map(({ agendamento, segmento, duracaoTotal }) => {
                  const estilo: Estilo = {
                    '--a': (segmento.inicio - faixa.inicio) / minutosVisiveis,
                    '--b': (segmento.fim - segmento.inicio) / minutosVisiveis,
                  }
                  const curto = segmento.fim - segmento.inicio < 75
                  return (
                    <li key={agendamento.id} className={curto ? 'bloco bloco--curto' : 'bloco'} style={estilo}>
                      <time dateTime={agendamento.inicio}>
                        {rotuloDoIntervalo(agendamento.inicio, agendamento.fim)}
                      </time>
                      <span className="duracao">{rotuloDuracao(duracaoTotal)}</span>
                    </li>
                  )
                })}
                {mostraAgora && (
                  <li
                    className="agora"
                    aria-hidden="true"
                    style={{ '--a': (minutoAgora - faixa.inicio) / minutosVisiveis } as Estilo}
                  />
                )}
              </ol>

              <div className="escala" aria-hidden="true">
                <span>{rotuloHora(faixa.inicio)}</span>
                <span>{rotuloHora(faixa.fim)}</span>
              </div>

              <ul className="legenda" aria-hidden="true">
                {itens.length === 0 ? (
                  <li className="legenda-livre">{carregando ? '…' : 'Livre'}</li>
                ) : (
                  itens.map(({ agendamento, duracaoTotal }) => (
                    <li key={agendamento.id}>
                      <span>{rotuloDoIntervalo(agendamento.inicio, agendamento.fim)}</span>
                      <span className="duracao">{rotuloDuracao(duracaoTotal)}</span>
                    </li>
                  ))
                )}
              </ul>

              {itens.length === 0 && !carregando && <p className="livre">Livre</p>}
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
