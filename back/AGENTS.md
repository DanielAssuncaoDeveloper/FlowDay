# Back — Development Guidelines

## Princípios

- .NET 10. Código e contratos em inglês. Método público com `/// <summary>` em português.
- Simplicidade e manutenibilidade. Não invente camada, pasta, interface ou dependência sem uso real ou aprovação prévia.
- Siga o padrão do projeto. Não mude convenção sem motivo e alinhamento.

## Arquitetura e responsabilidades

- API expõe HTTP. MCP expõe ferramentas. Agente recebe webhook e conduz a conversa.
- Projetos só se falam por contrato público. Não cruze implementação interna.
- Serviço aplica regra e controla persistência. Repositório consulta e faz tracking. Sem `SaveChanges` no repositório.
- Persistência via `CommitAsync`. Regra não fica em controller, repositório ou query.

## Organização

- Organize por capacidade. Tipos do mesmo contexto ficam juntos. Nomes em inglês.
- Evite `Helpers`, `Utils` e pastas sem responsabilidade clara. Não antecipe camada.

## DTOs e contratos de dados

- DTO explícito para entrada e saída. Separado da entidade de persistência.
- Não exponha entidade EF. Não misture DTO de entrada com saída. Mapeamento explícito; sem lib nova sem necessidade.

## Regras e validações

- Valide na entrada do serviço, antes de persistir.
- Não duplique a mesma regra em camadas diferentes. Rejeite com o status do contrato.

## Persistência

- EF Core e Postgres. Schema só por migration. Connection string no ambiente.
- `SaveChanges` só em `CommitAsync`. Antes de abrir transação, confirme a necessidade.
- Consulta de listagem no repositório, sempre com `AsNoTracking`. Filtro na query, nunca em memória. Não carregue o que não usa.

## APIs e contratos

- Rota, JSON e erro em inglês. Contrato descreve o recurso, não a tela.
- Sucesso devolve o recurso. Erro devolve `{ "error" }`. Preserve o que já existe.

## Erros

- Validação e conflito são resultado esperado, não exceção.
- Exceção = falha inesperada. Não engula erro. Não vaze detalhe interno.

## Testes

- xUnit. Regra com dependências falsas, sem banco e sem HTTP.
- Um comportamento por teste: sucesso, inválido, borda e conflito. Teste resultado, não implementação.

## Segurança e observabilidade

- Segredo só no ambiente. Nunca em código, log, imagem ou repo.
- Não logue token, credencial nem corpo cru. Logue operação, resultado, falha e id do recurso.

## Documentação

- Consulte `docs/` antes de mudar. Atualize changelog, arquitetura e decisões no mesmo PR.
- Não invente comportamento. Não documente o óbvio. Não apague histórico do changelog.

## Debug local (Visual Studio)

- O compose da raiz sobe a imagem única `back` (Api+Mcp+Agent). O VS **não** anexa debugger .NET nela.
- Para breakpoints: perfil Compose **Docker Compose (debug .NET)** (sobe postgres/waha/front, sem `back`) e F5 nos projetos com perfil **http** (portas 5080/5081/5082). Vários projetos: Solution → Set Startup Projects → Multiple.
- Alinhe senha/chave do `launchSettings.json` com o `.env` (defaults = `.env.example`). `Llm__ApiKey` pode ir no perfil do Agent ou no ambiente.
- `docker-compose.override.yml` na raiz fica vazio (só para o tooling do VS).

## Comportamento do agente

- Antes: leia a estrutura, reaproveite o padrão, veja impacto e conflitos.
- Durante: só o escopo pedido. Sem melhoria, refatoração ou dependência extra.
- Depois: rode os testes. Informe o que mudou, o que testou e o que ficou pendente, sem implementar por conta.
