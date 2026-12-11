# Arquitetura

> Documento alinhado ao código atual.

## Objetivo

Descrever a arquitetura atual. Reflete o código, não o plano.

## Componentes

| Componente | Projeto | Responsabilidade |
|---|---|---|
| API | `FlowDay.Agenda.Api` | HTTP de agenda (`/appointments`) e envio (`/messages` → WAHA) |
| MCP | `FlowDay.Mcp` | Tools MCP em `/mcp` que proxyam a API |
| Agente | `FlowDay.Agent` | Webhook WhatsApp, cache por `@lid`, envio via MCP |

## Fluxo WhatsApp (esta etapa)

```
WAHA --POST /webhooks/whatsapp--> Agent
Agent --tools/call send_message--> MCP /mcp
MCP --POST /messages--> Agenda.Api
Agenda.Api --POST /api/sendText--> WAHA
```

O Agent não chama WAHA nem a Agenda.Api direto para enviar. Nesta etapa não há LLM: a resposta é um placeholder fixo. `ILlmClient` existe só como extensão futura.

## Fronteiras

- Só contrato público entre projetos.
- Sem acesso a implementação interna.
- Sem regra de overlap no MCP; a API valida.

## Organização interna

- Código por capacidade (`Appointments/`, `Messages/`, `Tools/`, `Cache/`, …).
- Serviço coordena e aplica regra.
- Repositório consulta e faz tracking.
- Persistência via `CommitAsync` (agenda). `POST /messages` não usa banco.

## Contratos

- DTO na entrada e na saída. Sem entidade EF.
- Código em inglês. `/// <summary>` em português.
- Erro HTTP: `{ "error": "..." }`.
- Tools MCP: resultado estruturado `{ ok, status?, data?, error? }`.

## Persistência

- Postgres + EF Core. Schema por migration. Connection string externa.
- `SaveChanges` na unidade de trabalho.
- Listagem com `AsNoTracking`. Filtro na query, nunca em memória.
- Cache de conversa: memória local no Agent, TTL 10 minutos por `@lid`.

## Erros, segurança e logs

- Validação e conflito = resultado explícito. Exceção = inesperado.
- Sem detalhe interno na resposta. Segredo externo (`WAHA_*`, connection string).
- Log sem token, API key nem corpo cru da mensagem.

## Decisões

Registre em `docs/decisions/`: contexto, alternativas, decisão, consequências e status.

## Manutenção

Atualize quando a arquitetura mudar. Histórico detalhado fica no `CHANGELOG.md`. Não trate hipótese como fato.
