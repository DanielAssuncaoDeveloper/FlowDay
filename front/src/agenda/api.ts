import { fimUmaHoraDepois, sobrepoe } from './tempo.ts'

// GET /appointments?start=&end= usa o intervalo [start, end) em ISO-8601, offset −03:00.
// POST /appointments envia { start, end }. Sem end, a API assume 1 hora.
// Um 409 é conflito e o corpo traz { error }.

export type Agendamento = {
  id: string
  inicio: string
  fim: string
}

export type Intervalo = {
  inicio: string
  fim: string
}

export type CorpoAgendamento = {
  start: string
  end?: string
}

export type ResultadoCriacao =
  | { ok: true; agendamento: Agendamento }
  | { ok: false; conflito: true; conflitos: Intervalo[]; mensagem: string }
  | { ok: false; conflito: false; mensagem: string }

export function corpoDoPost(inicio: string, fim: string | null): CorpoAgendamento {
  if (fim) return { start: inicio, end: fim }
  return { start: inicio }
}

export async function listarAgendamentos(
  inicio: string,
  fim: string,
  sinal: AbortSignal,
): Promise<Agendamento[]> {
  const url = `/appointments?start=${encodeURIComponent(inicio)}&end=${encodeURIComponent(fim)}`
  const resposta = await fetch(url, {
    method: 'GET',
    headers: { Accept: 'application/json' },
    signal: sinal,
  })
  if (!resposta.ok) {
    throw new Error('Não foi possível carregar os agendamentos desta semana.')
  }
  let corpo: unknown
  try {
    corpo = await resposta.json()
  } catch {
    throw new Error('Não foi possível carregar os agendamentos desta semana.')
  }
  const brutos = extrairLista(corpo)
  if (!brutos) throw new Error('Não foi possível carregar os agendamentos desta semana.')
  const lista = brutos.flatMap((item, indice) => {
    const agendamento = normalizarAgendamento(item, indice)
    return agendamento ? [agendamento] : []
  })
  if (brutos.length > 0 && lista.length === 0) {
    throw new Error('Não foi possível carregar os agendamentos desta semana.')
  }
  return lista.filter((item) => sobrepoe(item.inicio, item.fim, inicio, fim))
}

export async function criarAgendamento(
  inicio: string,
  fim: string | null,
): Promise<ResultadoCriacao> {
  const resposta = await fetch('/appointments', {
    method: 'POST',
    headers: {
      Accept: 'application/json',
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(corpoDoPost(inicio, fim)),
  })
  const corpo = await lerCorpo(resposta)

  if (resposta.status === 409) {
    const conflitos = conflitosDoCorpo(corpo)
    const detalhe = mensagemDoCorpo(corpo)
    const mensagem = detalhe ?? 'Esse horário conflita com um agendamento existente.'
    return { ok: false, conflito: true, conflitos, mensagem }
  }

  if (!resposta.ok) {
    return {
      ok: false,
      conflito: false,
      mensagem: mensagemDoCorpo(corpo) ?? 'Não foi possível criar o agendamento.',
    }
  }

  const agendamento = normalizarAgendamento(corpo, 0)
  if (agendamento) return { ok: true, agendamento }

  const fimEfetivo = fim ?? fimUmaHoraDepois(inicio)
  return {
    ok: true,
    agendamento: { id: `${inicio}|${fimEfetivo}`, inicio, fim: fimEfetivo },
  }
}

async function lerCorpo(resposta: Response): Promise<unknown> {
  const texto = await resposta.text()
  if (!texto) return null
  try {
    return JSON.parse(texto) as unknown
  } catch {
    return texto
  }
}

function extrairLista(corpo: unknown): unknown[] | null {
  if (Array.isArray(corpo)) return corpo
  if (!corpo || typeof corpo !== 'object') return null
  const obj = corpo as Record<string, unknown>
  for (const chave of ['appointments']) {
    const valor = lerCampo(obj, chave)
    if (Array.isArray(valor)) return valor
  }
  return null
}

function normalizarAgendamento(valor: unknown, indice: number): Agendamento | null {
  if (!valor || typeof valor !== 'object' || Array.isArray(valor)) return null
  const obj = valor as Record<string, unknown>
  const inicio = lerTexto(obj, 'start')
  const fim = lerTexto(obj, 'end')
  if (!inicio || !fim) return null
  if (Number.isNaN(Date.parse(inicio)) || Number.isNaN(Date.parse(fim))) return null
  const id = lerTexto(obj, 'id') ?? `${inicio}|${fim}|${indice}`
  return { id, inicio, fim }
}

function conflitosDoCorpo(corpo: unknown): Intervalo[] {
  if (!corpo || typeof corpo !== 'object' || Array.isArray(corpo)) {
    return intervalosDe(corpo)
  }
  const obj = corpo as Record<string, unknown>
  const especifico = intervalosDe(
    lerCampo(obj, 'conflict') ?? lerCampo(obj, 'conflicts') ?? lerCampo(obj, 'appointment'),
  )
  if (especifico.length > 0) return especifico
  return intervalosDe(corpo)
}

function intervalosDe(valor: unknown): Intervalo[] {
  if (Array.isArray(valor)) return unico(valor.flatMap(intervalosDe))
  if (!valor || typeof valor !== 'object') return []
  const obj = valor as Record<string, unknown>
  const inicio = lerTexto(obj, 'start')
  const fim = lerTexto(obj, 'end')
  const proprio = inicio && fim ? [{ inicio, fim }] : []
  const aninhados = ['conflict', 'conflicts', 'appointment', 'appointments'].flatMap((chave) =>
    intervalosDe(lerCampo(obj, chave)),
  )
  return unico([...proprio, ...aninhados])
}

function unico(intervalos: Intervalo[]): Intervalo[] {
  const vistos = new Set<string>()
  return intervalos.filter((intervalo) => {
    const chave = `${intervalo.inicio}|${intervalo.fim}`
    if (vistos.has(chave)) return false
    vistos.add(chave)
    return true
  })
}

function mensagemDoCorpo(corpo: unknown): string | null {
  if (typeof corpo === 'string' && corpo.trim()) return corpo.trim()
  if (!corpo || typeof corpo !== 'object' || Array.isArray(corpo)) return null
  const obj = corpo as Record<string, unknown>
  for (const chave of ['error', 'mensagem', 'detail', 'title', 'message', 'erro']) {
    const valor = lerTexto(obj, chave)
    if (valor) return traduzirMensagem(valor)
  }
  return null
}

function traduzirMensagem(texto: string): string {
  if (texto === 'An appointment already exists in that time range.') {
    return 'Esse horário conflita com um agendamento existente.'
  }
  if (texto === 'End must be after start.') return 'O fim precisa ser depois do início.'
  if (texto === 'Start is required.' || texto === 'Start and end are required.') {
    return 'Não foi possível criar o agendamento.'
  }
  return texto
}

function lerCampo(obj: Record<string, unknown>, chave: string): unknown {
  if (chave in obj) return obj[chave]
  const pascal = chave.charAt(0).toUpperCase() + chave.slice(1)
  if (pascal in obj) return obj[pascal]
  return undefined
}

function lerTexto(obj: Record<string, unknown>, chave: string): string | null {
  const valor = lerCampo(obj, chave)
  if (typeof valor === 'string' && valor.trim()) return valor.trim()
  if (typeof valor === 'number' && Number.isFinite(valor)) return String(valor)
  return null
}
