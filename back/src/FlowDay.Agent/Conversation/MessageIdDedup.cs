using System.Collections.Concurrent;

namespace FlowDay.Agent.Conversation;

/// <summary>
/// Ignora MessageId repetido dentro do TTL para não processar retry do WAHA duas vezes.
/// </summary>
public sealed class MessageIdDedup(TimeProvider timeProvider)
{
    public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<string, DateTimeOffset> _seen = new(StringComparer.Ordinal);

    /// <summary>
    /// Devolve true se a mensagem deve ser processada. Id vazio sempre processa.
    /// </summary>
    public bool TryMark(string? messageId)
    {
        if (string.IsNullOrWhiteSpace(messageId))
        {
            return true;
        }

        var now = timeProvider.GetUtcNow();
        Cleanup(now);

        if (_seen.TryGetValue(messageId, out var seenAt) && now - seenAt <= Ttl)
        {
            return false;
        }

        _seen[messageId] = now;
        return true;
    }

    private void Cleanup(DateTimeOffset now)
    {
        foreach (var pair in _seen)
        {
            if (now - pair.Value > Ttl)
            {
                _seen.TryRemove(pair.Key, out _);
            }
        }
    }
}
