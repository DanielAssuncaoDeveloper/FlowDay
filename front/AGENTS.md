# Front

React + TypeScript (Vite). Texto da interface em português (`lang="pt-BR"`). Identificadores em inglês.

## Visual

Fontes já escolhidas, pelo pacote `@fontsource`: IBM Plex Sans, IBM Plex Serif e IBM Plex Mono. Não trocar a família.

Paleta já escolhida, em `:root`: branco quente `--fundo: #faf6f0` e `--papel: #fffdfa`; laranja `--laranja: #dd7434` e `--laranja-escuro: #b85a1f`. Não inventar outra paleta.

## Semana

A semana é uma linha do tempo: colunas de segunda a domingo, régua de horas e blocos no início e no fim. A semana é `[segunda 00:00, próxima segunda 00:00)` no fuso `America/Sao_Paulo` (`-03:00`). Não é uma grade de horários livres. Dia sem bloco está livre o dia inteiro.

## Contrato

- `GET /appointments?start=&end=` em ISO-8601 com offset `-03:00`, intervalo `[start, end)`. A resposta é uma lista de `{ "id", "start", "end" }`.
- `POST /appointments` envia `{ "start", "end" }`. Sem `end`, a API assume 1 hora.
- `409` é conflito e o corpo traz `{ "error" }`, em inglês.

Teste de horário e de contrato não sobe a API nem o banco.
