# Back

Solução `FlowDay.slnx`: `FlowDay.Agenda.Api`, `FlowDay.Mcp` e `FlowDay.Agent`. Tipo, método, rota e JSON em inglês. Todo método público leva `/// <summary>` em português.

`Nullable` e `ImplicitUsings` ficam ligados. Target `net10.0`.

## Agenda

Persistência com EF Core e o provider Npgsql. A tabela é `appointments`: `id` uuid, `starts_at` e `ends_at` em `timestamptz`, com `ends_at > starts_at`. Mudança de schema entra por migration. A connection string é `ConnectionStrings:Agenda`, vinda do ambiente.

- `GET /appointments?start=&end=` devolve, em ordem de `start`, os agendamentos que cruzam `[start, end)`. Os dois parâmetros são obrigatórios.
- `POST /appointments` recebe `{ "start", "end" }`. Sem `end`, o fim é `start` mais 1 hora. `201` devolve `{ "id", "start", "end" }`. `400` se o período for inválido. `409` devolve `{ "error" }` no conflito.

Sobreposição estrita, aberta no fim: `existing.Start < end && start < existing.End`. Diante de 10h–11h, 09h–10h e 11h–12h passam; 09h30–10h30 e 10h30–11h conflitam.

Nesta etapa a entidade não tem cliente, telefone nem `@lid`.

Testes em `back/tests`, xUnit, com repositório e unidade de trabalho falsos. Sem Postgres.

## MCP

Transporte HTTP em `/mcp`. Ferramentas desta etapa: consultar os agendamentos de um dia, criar um intervalo e enviar mensagem. O envio é rota da nossa API, que encaminha ao WAHA.

## Agente

`POST /webhooks/whatsapp` recebe o webhook. O cache é em memória, chave `@lid`, comparação ordinal. `@lid` vazio é erro. Duas conversas não compartilham estado. Sobreviver a um restart ainda não está decidido: o cache não é durável.
