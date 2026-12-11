import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import { createAppointment, createBody, listAppointments } from '../src/agenda/api.ts'
import {
  addDays,
  dayName,
  daysOfWeek,
  durationLabel,
  mondayOfWeek,
  overlaps,
  segmentInDay,
  visibleRange,
  weekLabel,
  weekRange,
} from '../src/agenda/time.ts'

/**
 * Troca o fetch global pelo falso durante o teste e restaura o original no fim.
 */
async function withFetch(fake: typeof fetch, run: () => Promise<void>) {
  const original = globalThis.fetch
  globalThis.fetch = fake
  try {
    await run()
  } finally {
    globalThis.fetch = original
  }
}

describe('linha do tempo do dia', () => {
  it('recorta no dia um agendamento que passa da meia-noite', () => {
    const dayStart = '2026-12-08T00:00:00-03:00'
    assert.deepEqual(segmentInDay('2026-12-08T10:00:00-03:00', '2026-12-08T11:30:00-03:00', dayStart), {
      start: 600,
      end: 690,
    })
    assert.deepEqual(segmentInDay('2026-12-08T23:00:00-03:00', '2026-12-09T01:00:00-03:00', dayStart), {
      start: 1380,
      end: 1440,
    })
  })

  it('mostra 07h–21h e estica até a hora cheia dos agendamentos de fora', () => {
    assert.deepEqual(visibleRange([]), { start: 420, end: 1260 })
    assert.deepEqual(visibleRange([{ start: 375, end: 450 }, { start: 1290, end: 1335 }]), {
      start: 360,
      end: 1380,
    })
  })

  it('escreve a duração em horas e minutos', () => {
    assert.equal(durationLabel(30), '30 min')
    assert.equal(durationLabel(60), '1h')
    assert.equal(durationLabel(150), '2h30')
  })
})

describe('semana', () => {
  it('começa na segunda e termina no domingo, em UTC−03', () => {
    const monday = mondayOfWeek(new Date('2026-12-10T15:00:00-03:00'))
    assert.deepEqual(monday, { year: 2026, month: 12, day: 7 })
    const range = weekRange(monday)
    assert.equal(range.start, '2026-12-07T00:00:00-03:00')
    assert.equal(range.end, '2026-12-14T00:00:00-03:00')
    assert.equal(weekLabel(monday), '7 a 13 de dezembro de 2026')

    const names = daysOfWeek(monday).map(dayName)
    assert.deepEqual(names, ['Segunda', 'Terça', 'Quarta', 'Quinta', 'Sexta', 'Sábado', 'Domingo'])
  })

  it('trata a madrugada UTC como o dia anterior em São Paulo', () => {
    const monday = mondayOfWeek(new Date('2026-12-07T02:30:00Z'))
    assert.deepEqual(monday, { year: 2026, month: 11, day: 30 })
  })

  it('não coloca no dia seguinte um intervalo que só encosta na meia-noite', () => {
    const monday = { year: 2026, month: 12, day: 7 }
    const sunday = daysOfWeek(monday)[6]
    const nextMonday = addDays(monday, 7)
    const start = '2026-12-13T23:00:00-03:00'
    const end = '2026-12-14T00:00:00-03:00'
    assert.equal(overlaps(start, end, '2026-12-13T00:00:00-03:00', '2026-12-14T00:00:00-03:00'), true)
    assert.equal(
      overlaps(
        start,
        end,
        `2026-12-${String(sunday.day).padStart(2, '0')}T00:00:00-03:00`,
        `2026-12-${String(nextMonday.day).padStart(2, '0')}T00:00:00-03:00`,
      ),
      true,
    )
    assert.equal(overlaps(start, end, '2026-12-14T00:00:00-03:00', '2026-12-15T00:00:00-03:00'), false)
  })
})

describe('post de agendamento', () => {
  it('omite o fim para a API assumir 1 hora', () => {
    assert.deepEqual(createBody('2026-12-08T09:00:00-03:00', null), {
      start: '2026-12-08T09:00:00-03:00',
    })
  })

  it('envia o fim quando ele foi informado', () => {
    assert.deepEqual(createBody('2026-12-08T09:00:00-03:00', '2026-12-08T10:30:00-03:00'), {
      start: '2026-12-08T09:00:00-03:00',
      end: '2026-12-08T10:30:00-03:00',
    })
  })

  it('devolve o conflito quando a API responde 409', async () => {
    await withFetch(
      async (input, init) => {
        const url = new URL(String(input), 'http://localhost')
        assert.equal(url.pathname, '/appointments')
        assert.deepEqual(JSON.parse(String(init?.body)), { start: '2026-12-08T10:30:00-03:00' })
        return new Response(JSON.stringify({ error: 'An appointment already exists in that time range.' }), {
          status: 409,
          headers: { 'Content-Type': 'application/json' },
        })
      },
      async () => {
        const result = await createAppointment('2026-12-08T10:30:00-03:00', null)
        if (result.ok || !result.conflict) throw new Error('esperava conflito')
        assert.equal(result.message, 'Esse horário conflita com um agendamento existente.')
        assert.deepEqual(result.conflicts, [])
      },
    )
  })

  it('lista só o que cruza o intervalo pedido', async () => {
    await withFetch(
      async (input) => {
        const url = new URL(String(input), 'http://localhost')
        assert.equal(url.pathname, '/appointments')
        assert.equal(url.searchParams.get('start'), '2026-12-07T00:00:00-03:00')
        assert.equal(url.searchParams.get('end'), '2026-12-14T00:00:00-03:00')
        return new Response(
          JSON.stringify([
            { id: 'inside', start: '2026-12-08T10:00:00-03:00', end: '2026-12-08T11:00:00-03:00' },
            { id: 'outside', start: '2026-12-15T16:00:00-03:00', end: '2026-12-15T17:00:00-03:00' },
            { id: 'edge', start: '2026-12-07T00:00:00-03:00', end: '2026-12-07T00:00:00-03:00' },
          ]),
          { status: 200, headers: { 'Content-Type': 'application/json' } },
        )
      },
      async () => {
        const list = await listAppointments(
          '2026-12-07T00:00:00-03:00',
          '2026-12-14T00:00:00-03:00',
          new AbortController().signal,
        )
        assert.deepEqual(list.map((item) => item.id), ['inside'])
      },
    )
  })
})
