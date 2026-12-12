# 0001 — Loop LLM Gemini e tools MCP

## Status

Accepted

## Contexto

O Agent já recebia o webhook do WAHA, mantinha histórico por `@lid` e respondia com placeholder via MCP `send_message`. Era preciso ligar um modelo gratuito, iterar tools MCP e responder no WhatsApp sem bloquear o webhook.

## Decisão

- Cliente HTTP OpenAI-compatível (`OpenAiChatLlmClient`) contra o endpoint Gemini Developer API, sem SDK de provedor.
- Loop no `ConversationService`: até `MaxIterations` (10) rodadas com tools; `send_message` entra na lista de tools da LLM e deve ser a última ação.
- Sem `tool_calls`, até `ToolRequiredAttempts` (3) retries com lembrete; depois `FallbackReply`.
- Webhook responde `200` na hora e processa em `Task` com `IServiceScopeFactory` (sem Channel/`BackgroundService` nesta entrega).
- Dedup de `MessageId` com TTL 10 min.
- Validação de `Llm__ApiKey` (e demais pré-condições do request) fica no `OpenAiChatLlmClient`. Qualquer `LlmClientException` — incluindo chave ausente — flui para `FallbackReply`. Não há ramo de placeholder no `ConversationService`.
- Sem retry automático em 429/5xx/rede; uma tentativa e fallback.

## Alternativas

- Channel bounded + `BackgroundService` (previsto na issue): adiado; Task no webhook basta no protótipo.
- Tirar `send_message` das tools e deixar o Agent enviar o texto final: rejeitado; a LLM decide as ações com contexto completo.
- `MaxIterations = 4`: ampliado para 10.
- Sem chave → placeholder (`Recebi sua mensagem.`): rejeitado; o client falha e o Agent manda o fallback.
- Groq / OpenRouter free: descartados (TPM curto / tool calling instável).

## Consequências

- Texto do WhatsApp e resultados de tools vão ao provedor no free tier.
- Queda do processo entre o `200` e o envio perde a resposta; sem backpressure de fila.
- Compose sem `Llm__ApiKey` responde o fallback no WhatsApp, não o placeholder antigo.
- Trocar provedor depois é `BaseUrl` + `Model` + `ApiKey`.
