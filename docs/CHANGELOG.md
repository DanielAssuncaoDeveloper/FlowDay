# Changelog

Mudanças funcionais, técnicas e arquiteturais. Sem diário de commit.

## [Unreleased]

### Added
- VS: `back/docker-compose.dcproj` aponta ao compose da raiz; F5 com `StartDebugging` em Api/Mcp/Agent.
- Compose: serviços `flowday.agenda.api`, `flowday.mcp` e `flowday.agent` (Dockerfile por projeto).
- API: `POST /messages` encaminha texto ao WAHA (`sendText`) e responde `202` no aceite.
- MCP: tools `appointments_list`, `appointments_create` e `send_message` como proxy HTTP da Agenda.Api.
- Agent: webhook `POST /webhooks/whatsapp`, cache por `@lid` (TTL 10 min) e envio da resposta placeholder via MCP `send_message`, sem LLM.
- Agent: loop LLM Gemini (OpenAI-compat) com tools MCP (`MaxIterations` 10, tool obrigatória com até 3 tentativas) e `docs/decisions/0001-llm-loop.md`.

### Changed
- Compose: Api/Mcp/Agent deixam de compartilhar um container; URLs internas usam DNS do Compose (`flowday.agenda.api`, `flowday.mcp`).
- Compose/env: `WAHA_BASE_URL`, `WAHA_SESSION`, `AgendaApi__BaseUrl` e `Mcp__Url` para ligar API, MCP e Agent.
- Agent: webhook responde `200` e processa em background; dedup de `MessageId` (TTL 10 min).
- Compose/env: `Llm__BaseUrl`, `Llm__ApiKey` e `Llm__Model` (chave só no `.env` local).
- Agent: sem `Llm__ApiKey` (ou qualquer falha do client LLM) envia `FallbackReply`, não o placeholder.

### Fixed
- Nenhuma.

### Removed
- Compose: imagem única `back` / `back/Dockerfile` multi-processo.
- Agent: ramo de placeholder `Recebi sua mensagem.` no fluxo com LLM; validação de chave fica no `OpenAiChatLlmClient`.

### Technical notes
- WAHA 4xx no envio mapeia para `502`; timeout/indisponibilidade para `503`.
- Transporte MCP: Streamable HTTP em `/mcp` (stateless).
- Testes novos: `FlowDay.Mcp.Tests` e `FlowDay.Agent.Tests` (só fakes).

---

## Como registrar

- Use `[Unreleased]` até publicar.
- Agrupe em Added / Changed / Fixed / Removed.
- Descreva impacto, não arquivo. Cite PR quando houver.
- Não apague histórico. Não invente data, versão ou comportamento.
