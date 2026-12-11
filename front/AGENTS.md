# Front — Development Guidelines

## Princípios

- React + TypeScript. Código, props, tipos, arquivos e ids em inglês. Texto da interface e comentários em português.
- Simplicidade e manutenibilidade. Não invente pasta, componente, hook, store ou dependência sem uso real ou aprovação prévia.
- Antes de implementar, investigue o projeto. Respeite o padrão que já existe. Não mude convenção sem motivo e alinhamento.
- Só o escopo pedido. Sem melhoria, refatoração ou dependência extra. Sem lib nova sem justificativa.

## Componentização

- Um componente, uma responsabilidade. Extraia quando houver reuso real ou complexidade clara.
- Props tipadas. Sem prop drilling profundo: suba estado ou passe por composição.
- Não misture layout, regra de tela e chamada de API no mesmo arquivo sem necessidade.

## Organização de páginas e componentes

- Organize por capacidade ou rota. Tipos do mesmo contexto ficam juntos.
- Página orquestra. Componente apresenta e recebe eventos.
- Evite `Helpers`, `Utils` e pastas sem responsabilidade clara. Não antecipe estrutura.

## Gerenciamento de estado

- Prefira estado local. Suba só o que a árvore precisa compartilhar.
- Estado de servidor (lista, detalhe, mutação) fica perto da chamada de API, não espalhado em store global.
- Não introduza lib de estado sem uso real ou aprovação prévia.

## Comunicação com APIs

- Um módulo por recurso ou contrato. Tipagem alinhada ao back.
- Trate sucesso, erro e carregamento de forma explícita. Preserve o formato de erro `{ "error" }`.
- Não invente campo, rota ou payload. Não esconda falha de rede.

## Formulários e validações

- Valide na entrada do formulário, antes de enviar.
- Mensagem clara no campo ou no formulário. Mantenha o modal ou a tela abertos no erro esperado (ex.: conflito).
- Não duplique a mesma regra em vários componentes.

## Estilização e responsividade

- Siga a paleta, tipografia e tokens já definidos no projeto.
- Desktop e mobile. Sem estilo mágico solto. Prefira CSS do projeto a lib nova.
- Sem card, pill ou efeito visual fora do padrão atual.

## Acessibilidade

- Controles com nome acessível. Foco visível. Teclado alcança ação principal.
- Não dependa só de cor para informar erro ou estado.

## Testes

- Teste comportamento visível: navegação, envio, erro e caso feliz.
- Um comportamento por teste. Prefira o que o usuário vê ao detalhe de implementação.
- Não dependa de rede real quando um double resolver.

## Documentação

- Consulte `docs/` e o `AGENTS.md` da raiz/back quando o contrato mudar.
- Atualize changelog e docs no mesmo PR. Não invente comportamento.

## Comportamento do agente

- Antes: leia a estrutura, reaproveite o padrão, veja impacto e conflitos.
- Durante: só o escopo pedido.
- Depois: rode os testes. Informe o que mudou, o que testou e o que ficou pendente, sem implementar por conta.
