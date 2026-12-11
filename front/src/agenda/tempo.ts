export const FUSO = 'America/Sao_Paulo'
export const OFFSET = '-03:00'

const DIAS_EN: Record<string, number> = {
  Sun: 0,
  Mon: 1,
  Tue: 2,
  Wed: 3,
  Thu: 4,
  Fri: 5,
  Sat: 6,
}

export const NOMES_DIA = [
  'Domingo',
  'Segunda',
  'Terça',
  'Quarta',
  'Quinta',
  'Sexta',
  'Sábado',
] as const

const MESES = [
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

const MESES_CURTOS = [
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

export type DiaCivil = {
  ano: number
  mes: number
  dia: number
}

export type InstanteCivil = DiaCivil & {
  hora: number
  minuto: number
  diaSemana: number
}

export function partesNoFuso(instante: Date): InstanteCivil {
  const formatador = new Intl.DateTimeFormat('en-US', {
    timeZone: FUSO,
    weekday: 'short',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  })
  const partes = Object.fromEntries(
    formatador.formatToParts(instante).map((parte) => [parte.type, parte.value]),
  )
  const diaSemana = DIAS_EN[partes.weekday ?? '']
  if (diaSemana === undefined) {
    throw new Error(`Dia da semana desconhecido: ${partes.weekday}`)
  }
  const hora = Number(partes.hour) === 24 ? 0 : Number(partes.hour)
  return {
    ano: Number(partes.year),
    mes: Number(partes.month),
    dia: Number(partes.day),
    hora,
    minuto: Number(partes.minute),
    diaSemana,
  }
}

function dois(valor: number): string {
  return String(valor).padStart(2, '0')
}

function quatro(valor: number): string {
  return String(valor).padStart(4, '0')
}

export function isoNoFuso(
  ano: number,
  mes: number,
  dia: number,
  hora = 0,
  minuto = 0,
): string {
  return `${quatro(ano)}-${dois(mes)}-${dois(dia)}T${dois(hora)}:${dois(minuto)}:00${OFFSET}`
}

export function adicionarDias(dia: DiaCivil, quantidade: number): DiaCivil {
  const instante = new Date(isoNoFuso(dia.ano, dia.mes, dia.dia))
  const seguinte = new Date(instante.getTime() + quantidade * 24 * 60 * 60 * 1000)
  const partes = partesNoFuso(seguinte)
  return { ano: partes.ano, mes: partes.mes, dia: partes.dia }
}

export function compararDias(a: DiaCivil, b: DiaCivil): number {
  if (a.ano !== b.ano) return a.ano - b.ano
  if (a.mes !== b.mes) return a.mes - b.mes
  return a.dia - b.dia
}

export function segundaDaSemana(referencia: Date): DiaCivil {
  const partes = partesNoFuso(referencia)
  const distancia = (partes.diaSemana + 6) % 7
  return adicionarDias(partes, -distancia)
}

export function diasDaSemana(segunda: DiaCivil): DiaCivil[] {
  return Array.from({ length: 7 }, (_, indice) => adicionarDias(segunda, indice))
}

/** Semana [segunda 00:00, próxima segunda 00:00) no fuso UTC−03. */
export function intervaloDaSemana(segunda: DiaCivil): { inicio: string; fim: string } {
  const proxima = adicionarDias(segunda, 7)
  return {
    inicio: isoNoFuso(segunda.ano, segunda.mes, segunda.dia),
    fim: isoNoFuso(proxima.ano, proxima.mes, proxima.dia),
  }
}

export function sobrepoe(
  inicio: string,
  fim: string,
  limiteInicio: string,
  limiteFim: string,
): boolean {
  const a0 = Date.parse(inicio)
  const a1 = Date.parse(fim)
  const b0 = Date.parse(limiteInicio)
  const b1 = Date.parse(limiteFim)
  if ([a0, a1, b0, b1].some((valor) => Number.isNaN(valor))) return false
  return a0 < b1 && a1 > b0
}

export function nomeDoDia(dia: DiaCivil): string {
  return NOMES_DIA[partesNoFuso(new Date(isoNoFuso(dia.ano, dia.mes, dia.dia))).diaSemana]
}

export function mesmoDia(a: DiaCivil, b: DiaCivil): boolean {
  return a.ano === b.ano && a.mes === b.mes && a.dia === b.dia
}

export function rotuloDaSemana(segunda: DiaCivil): string {
  const domingo = adicionarDias(segunda, 6)
  if (segunda.ano === domingo.ano && segunda.mes === domingo.mes) {
    return `${segunda.dia} a ${domingo.dia} de ${MESES[segunda.mes - 1]} de ${segunda.ano}`
  }
  if (segunda.ano === domingo.ano) {
    return `${segunda.dia} de ${MESES[segunda.mes - 1]} a ${domingo.dia} de ${MESES[domingo.mes - 1]} de ${segunda.ano}`
  }
  return `${segunda.dia} de ${MESES[segunda.mes - 1]} de ${segunda.ano} a ${domingo.dia} de ${MESES[domingo.mes - 1]} de ${domingo.ano}`
}

export function rotuloDoDia(dia: DiaCivil): string {
  return `${dia.dia} ${MESES_CURTOS[dia.mes - 1]}`
}

export function formatarHora(iso: string): string {
  return new Intl.DateTimeFormat('pt-BR', {
    timeZone: FUSO,
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  }).format(new Date(iso))
}

export function rotuloDoIntervalo(inicio: string, fim: string): string {
  const a = partesNoFuso(new Date(inicio))
  const b = partesNoFuso(new Date(fim))
  const horaInicio = formatarHora(inicio)
  const horaFim = formatarHora(fim)
  if (mesmoDia(a, b)) return `${horaInicio} – ${horaFim}`
  return `${dois(a.dia)}/${dois(a.mes)} ${horaInicio} – ${dois(b.dia)}/${dois(b.mes)} ${horaFim}`
}

export function isoDoCampo(valor: string): string | null {
  const casado = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})$/.exec(valor.trim())
  if (!casado) return null
  const iso = `${casado[1]}-${casado[2]}-${casado[3]}T${casado[4]}:${casado[5]}:00${OFFSET}`
  if (Number.isNaN(Date.parse(iso))) return null
  return iso
}

export function campoDoDia(dia: DiaCivil, hora: number, minuto: number): string {
  return `${quatro(dia.ano)}-${dois(dia.mes)}-${dois(dia.dia)}T${dois(hora)}:${dois(minuto)}`
}

export function sugestaoDeInicio(segunda: DiaCivil, agora = new Date()): string {
  const hoje = partesNoFuso(agora)
  const hojeDia = { ano: hoje.ano, mes: hoje.mes, dia: hoje.dia }
  const depoisDaSemana = adicionarDias(segunda, 7)
  const nestaSemana =
    compararDias(hojeDia, segunda) >= 0 && compararDias(hojeDia, depoisDaSemana) < 0
  if (!nestaSemana) return campoDoDia(segunda, 9, 0)

  let hora = hoje.minuto === 0 ? hoje.hora : hoje.hora + 1
  let dia = hojeDia
  if (hora >= 24) {
    hora = 0
    dia = adicionarDias(hojeDia, 1)
  }
  return campoDoDia(dia, hora, 0)
}

export type Segmento = {
  inicio: number
  fim: number
}

const MINUTOS_DO_DIA = 24 * 60

export function segmentoNoDia(inicio: string, fim: string, inicioDoDia: string): Segmento {
  const base = Date.parse(inicioDoDia)
  const a = Math.round((Date.parse(inicio) - base) / 60000)
  const b = Math.round((Date.parse(fim) - base) / 60000)
  return { inicio: Math.max(0, a), fim: Math.min(MINUTOS_DO_DIA, b) }
}

export function faixaVisivel(segmentos: Segmento[], inicioPadrao = 7 * 60, fimPadrao = 21 * 60): Segmento {
  let inicio = inicioPadrao
  let fim = fimPadrao
  for (const segmento of segmentos) {
    inicio = Math.min(inicio, Math.floor(segmento.inicio / 60) * 60)
    fim = Math.max(fim, Math.ceil(segmento.fim / 60) * 60)
  }
  return { inicio, fim }
}

export function rotuloDuracao(minutos: number): string {
  const horas = Math.floor(minutos / 60)
  const resto = minutos % 60
  if (horas === 0) return `${resto} min`
  if (resto === 0) return `${horas}h`
  return `${horas}h${dois(resto)}`
}

export function rotuloHora(minutos: number): string {
  return `${dois(Math.floor(minutos / 60))}h`
}

export function fimUmaHoraDepois(inicio: string): string {
  return new Date(Date.parse(inicio) + 60 * 60 * 1000).toISOString()
}
