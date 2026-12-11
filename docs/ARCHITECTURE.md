# Arquitetura

> Documento inicial. Pontos **A confirmar** só saem depois de checar o código ou a decisão.

## Objetivo

Descrever a arquitetura atual. Reflete o código, não o plano.

## Componentes

| Componente | Responsabilidade |
|---|---|
| API | Contratos HTTP |
| MCP | Ferramentas para o modelo |
| Agente | Webhook e conversa |

**A confirmar:** nomes dos projetos, dependências e comunicação.

## Fronteiras

- Só contrato público entre projetos.
- Sem acesso a implementação interna.
- Sem regra duplicada.

**A confirmar:** contratos públicos atuais.

## Organização interna

- Código por capacidade.
- Serviço coordena e aplica regra.
- Repositório consulta e faz tracking.
- Persistência via `CommitAsync`.

## Contratos

- DTO na entrada e na saída. Sem entidade EF.
- Código em inglês. `/// <summary>` em português.

**A confirmar:** versionamento, serialização, paginação e erro padronizado.

## Persistência

- Postgres + EF Core. Schema por migration. Connection string externa.
- `SaveChanges` na unidade de trabalho. Antes de abrir transação, confirme a necessidade.
- Listagem com `AsNoTracking`. Filtro na query, nunca em memória.

**A confirmar:** entidades, índices, concorrência e política de migrations.

## Erros, segurança e logs

- Validação e conflito = resultado explícito. Exceção = inesperado.
- Sem detalhe interno na resposta. Segredo externo. Log sem token nem corpo cru.

## Decisões

Registre em `docs/decisions/`: contexto, alternativas, decisão, consequências e status.

## Manutenção

Atualize quando a arquitetura mudar. Histórico detalhado fica no `CHANGELOG.md`. Não trate hipótese como fato.
