import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import { corpoDoPost, criarAgendamento, listarAgendamentos } from '../src/agenda/api.ts'
import {
  adicionarDias,
  diasDaSemana,
  intervaloDaSemana,
  nomeDoDia,
  rotuloDaSemana,
  segundaDaSemana,
  sobrepoe,
} from '../src/agenda/tempo.ts'

describe('semana', () => {
  it('começa na segunda e termina no domingo, em UTC−03', () => {
    const segunda = segundaDaSemana(new Date('2026-12-10T15:00:00-03:00'))
    assert.deepEqual(segunda, { ano: 2026, mes: 12, dia: 7 })
    const intervalo = intervaloDaSemana(segunda)
    assert.equal(intervalo.inicio, '2026-12-07T00:00:00-03:00')
    assert.equal(intervalo.fim, '2026-12-14T00:00:00-03:00')
    assert.equal(rotuloDaSemana(segunda), '7 a 13 de dezembro de 2026')

    const nomes = diasDaSemana(segunda).map(nomeDoDia)
    assert.deepEqual(nomes, ['Segunda', 'Terça', 'Quarta', 'Quinta', 'Sexta', 'Sábado', 'Domingo'])
  })

  it('trata a madrugada UTC como o dia anterior em São Paulo', () => {
    const segunda = segundaDaSemana(new Date('2026-12-07T02:30:00Z'))
    assert.deepEqual(segunda, { ano: 2026, mes: 11, dia: 30 })
  })

  it('não coloca no dia seguinte um intervalo que só encosta na meia-noite', () => {
    const segunda = { ano: 2026, mes: 12, dia: 7 }
    const dias = diasDaSemana(segunda)
    const domingo = dias[6]
    const proxima = adicionarDias(segunda, 7)
    const inicio = '2026-12-13T23:00:00-03:00'
    const fim = '2026-12-14T00:00:00-03:00'
    assert.equal(
      sobrepoe(inicio, fim, '2026-12-13T00:00:00-03:00', '2026-12-14T00:00:00-03:00'),
      true,
    )
    assert.equal(
      sobrepoe(
        inicio,
        fim,
        `2026-12-${String(domingo.dia).padStart(2, '0')}T00:00:00-03:00`,
        `2026-12-${String(proxima.dia).padStart(2, '0')}T00:00:00-03:00`,
      ),
      true,
    )
    assert.equal(sobrepoe(inicio, fim, '2026-12-14T00:00:00-03:00', '2026-12-15T00:00:00-03:00'), false)
  })
})

describe('post de agendamento', () => {
  it('envia duração de 1 hora quando não há fim', () => {
    assert.deepEqual(corpoDoPost('2026-12-08T09:00:00-03:00', null), {
      inicio: '2026-12-08T09:00:00-03:00',
      duracao: '01:00:00',
    })
  })

  it('envia o fim quando ele foi informado', () => {
    assert.deepEqual(corpoDoPost('2026-12-08T09:00:00-03:00', '2026-12-08T10:30:00-03:00'), {
      inicio: '2026-12-08T09:00:00-03:00',
      fim: '2026-12-08T10:30:00-03:00',
    })
  })

  it('devolve o conflito quando a API responde 409', async () => {
    const original = globalThis.fetch
    globalThis.fetch = async (_entrada, init) => {
      const corpo = JSON.parse(String(init?.body))
      assert.equal(corpo.duracao, '01:00:00')
      assert.equal(corpo.fim, undefined)
      return new Response(
        JSON.stringify({
          mensagem: 'Horário ocupado.',
          conflito: {
            inicio: '2026-12-08T10:00:00-03:00',
            fim: '2026-12-08T11:00:00-03:00',
          },
        }),
        { status: 409, headers: { 'Content-Type': 'application/json' } },
      )
    }
    try {
      const resultado = await criarAgendamento('2026-12-08T10:30:00-03:00', null)
      if (!resultado.ok && resultado.conflito) {
        assert.equal(resultado.mensagem, 'Horário ocupado.')
        assert.deepEqual(resultado.conflitos, [
          { inicio: '2026-12-08T10:00:00-03:00', fim: '2026-12-08T11:00:00-03:00' },
        ])
      } else {
        throw new Error('esperava conflito')
      }
    } finally {
      globalThis.fetch = original
    }
  })

  it('lista só o que cruza o intervalo pedido', async () => {
    const original = globalThis.fetch
    globalThis.fetch = async (entrada) => {
      const url = new URL(String(entrada), 'http://localhost')
      assert.equal(url.pathname, '/agendamentos')
      assert.equal(url.searchParams.get('inicio'), '2026-12-07T00:00:00-03:00')
      assert.equal(url.searchParams.get('fim'), '2026-12-14T00:00:00-03:00')
      return new Response(
        JSON.stringify([
          { id: 'dentro', inicio: '2026-12-08T10:00:00-03:00', fim: '2026-12-08T11:00:00-03:00' },
          { id: 'fora', inicio: '2026-12-15T16:00:00-03:00', fim: '2026-12-15T17:00:00-03:00' },
          { id: 'borda', inicio: '2026-12-07T00:00:00-03:00', fim: '2026-12-07T00:00:00-03:00' },
        ]),
        { status: 200, headers: { 'Content-Type': 'application/json' } },
      )
    }
    try {
      const lista = await listarAgendamentos(
        '2026-12-07T00:00:00-03:00',
        '2026-12-14T00:00:00-03:00',
        new AbortController().signal,
      )
      assert.deepEqual(lista.map((item) => item.id), ['dentro'])
    } finally {
      globalThis.fetch = original
    }
  })
})
