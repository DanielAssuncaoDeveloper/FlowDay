# Arquitetura

> Documento alinhado ao código atual.

## Objetivo

Descrever a arquitetura atual. Reflete o código, não o plano.

## Componentes

| Componente | Projeto | Container Compose | Responsabilidade |
|---|---|---|---|
| API | `FlowDay.Agenda.Api` | `flowday.agenda.api` | HTTP de agenda (`/appointments`) e envio (`/messages` → WAHA) |
| MCP | `FlowDay.Mcp` | `flowday.mcp` | Tools MCP em `/mcp` que proxyam a API |
| Agente | `FlowDay.Agent` | `flowday.agent` | Webhook WhatsApp, cache por `@lid`, loop LLM ↔ MCP, envio via tools |

## Fluxo WhatsApp

```
WAHA --POST /webhooks/whatsapp--> Agent (200 imediato + Task)
Agent --chat/completions--> Gemini (OpenAI-compat), se Llm__ApiKey
Agent --tools/call (appointments_*, send_message)--> MCP /mcp
MCP --HTTP--> Agenda.Api
Agenda.Api --POST /api/sendText--> WAHA (quando send_message)
```

O Agent não chama WAHA nem a Agenda.Api direto. A LLM vê todas as tools MCP (incluindo `send_message`) e deve encerrar o turno chamando `send_message`. Falha do client LLM (chave ausente, rede, 4xx/5xx) → `FallbackReply` via `send_message`. Dedup de `MessageId` (TTL 10 min). Detalhes do loop: [decisions/0001-llm-loop.md](decisions/0001-llm-loop.md).

## Fronteiras

- Só contrato público entre projetos.
- Sem acesso a implementação interna.
- Sem regra de overlap no MCP; a API valida.

## Organização interna

- Código por capacidade (`Appointments/`, `Messages/`, `Tools/`, `Cache/`, `Llm/`, `Conversation/`, …).
- Serviço coordena e aplica regra.
- Repositório consulta e faz tracking.
- Persistência via `CommitAsync` (agenda). `POST /messages` não usa banco.

## Contratos

- DTO na entrada e na saída. Sem entidade EF.
- Código em inglês. `/// <summary>` em português.
- Erro HTTP: `{ "error": "..." }`.
- Tools MCP: resultado estruturado `{ ok, status?, data?, error? }`.
- LLM: completions OpenAI-compat com `tools` / `tool_calls`.

## Persistência

- Postgres + EF Core. Schema por migration. Connection string externa.
- `SaveChanges` na unidade de trabalho.
- Listagem com `AsNoTracking`. Filtro na query, nunca em memória.
- Cache de conversa: memória local no Agent, TTL 10 minutos por `@lid` (só turnos `user`/`assistant` enviados).

## Erros, segurança e logs

- Validação e conflito = resultado explícito. Exceção = inesperado.
- Sem detalhe interno na resposta. Segredo externo (`WAHA_*`, `Llm__ApiKey`, connection string).
- Log sem token, API key, prompt, argumentos de tool nem corpo cru da mensagem.

## Decisões

Registre em `docs/decisions/`: contexto, alternativas, decisão, consequências e status.

## Manutenção

Atualize quando a arquitetura mudar. Histórico detalhado fica no `CHANGELOG.md`. Não trate hipótese como fato.
