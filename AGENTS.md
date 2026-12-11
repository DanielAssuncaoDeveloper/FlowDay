# FlowDay

O detalhe de cada lado está em `back/AGENTS.md` e `front/AGENTS.md`.

## Stack

Docker Compose na raiz sobe quatro serviços:

- `front`: React + TypeScript (Vite).
- `back`: .NET 10, solução `back/FlowDay.slnx`. A imagem publica três processos: `FlowDay.Agenda.Api` (8080), `FlowDay.Mcp` (8081) e `FlowDay.Agent` (8082).
- `postgres`: Postgres 19, banco `agenda`.
- `waha`: `devlikeapro/waha:latest-2026.11.1`.

## Fuso

UTC−03 (`America/Sao_Paulo`). Horário em ISO-8601 com offset `-03:00`. Qualquer hora do dia vale, se o intervalo estiver livre.

## Segredos

Só no `.env`, a partir de `.env.example`. Não commitar `.env`. Não colocar senha, chave ou connection string na imagem, no código ou no `appsettings`.

## Código

Identificadores, rotas, JSON e mensagens da API em inglês. Cada método público leva `/// <summary>` em português.

Teste unitário não abre banco: o repositório entra por fake. Pull request aponta para `main`.

## Agenda, nesta etapa

O agendamento guarda só início e fim. Sem cliente, telefone ou `@lid`. Não há lista de horários livres: a API devolve o que já está ocupado. Conflito é sobreposição estrita; bordas que só se encostam passam. Sem fim, a duração é 1 hora. Cancelar e remarcar ficam fora.

O agente não inicia conversa. O cache da conversa é local e separado por `@lid`. A LLM não fala com o WAHA direto.
