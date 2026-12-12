using System.Collections.Concurrent;

namespace FlowDay.Agent.Cache;

public sealed class LidCache(TimeProvider timeProvider)
{
    public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<string, LidEntry> _entries = new(StringComparer.Ordinal);

    /// <summary>
    /// Obtém a conversa do @lid, renovando o TTL. Expira e recria quando passou de 10 minutos.
    /// </summary>
    public LidEntry GetOrCreate(string lid, string to)
    {
        if (string.IsNullOrWhiteSpace(lid))
        {
            throw new ArgumentException("Lid is required.", nameof(lid));
        }

        var now = timeProvider.GetUtcNow();
        while (true)
        {
            var entry = _entries.GetOrAdd(lid, static key => new LidEntry(key));
            lock (entry.SyncRoot)
            {
                if (entry.IsExpired(now, Ttl))
                {
                    entry.Reset(to, now);
                    return entry;
                }

                if (!_entries.TryGetValue(lid, out var current) || !ReferenceEquals(current, entry))
                {
                    continue;
                }

                entry.Touch(to, now);
                return entry;
            }
        }
    }

    /// <summary>
    /// Lê a conversa sem renovar o TTL. Devolve null se não existir ou estiver expirada.
    /// </summary>
    public LidEntry? TryGet(string lid)
    {
        if (!_entries.TryGetValue(lid, out var entry))
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        lock (entry.SyncRoot)
        {
            if (entry.IsExpired(now, Ttl))
            {
                _entries.TryRemove(new KeyValuePair<string, LidEntry>(lid, entry));
                return null;
            }

            return entry;
        }
    }
}

public sealed class LidEntry
{
    private readonly List<ConversationTurn> _turns = [];

    public LidEntry(string lid)
    {
        Lid = lid;
    }

    public object SyncRoot { get; } = new();

    /// <summary>
    /// Serializa o atendimento completo do @lid (MCP/LLM fora do SyncRoot).
    /// </summary>
    public SemaphoreSlim Gate { get; } = new(1, 1);

    public string Lid { get; }

    public string To { get; private set; } = string.Empty;

    public DateTimeOffset LastActivityUtc { get; private set; }

    public IReadOnlyList<ConversationTurn> Turns
    {
        get
        {
            lock (SyncRoot)
            {
                return _turns.ToArray();
            }
        }
    }

    /// <summary>
    /// Indica se a conversa passou do TTL desde a última atividade.
    /// </summary>
    public bool IsExpired(DateTimeOffset now, TimeSpan ttl)
        => LastActivityUtc != default && now - LastActivityUtc > ttl;

    /// <summary>
    /// Limpa o histórico e reinicia o TTL.
    /// </summary>
    public void Reset(string to, DateTimeOffset now)
    {
        _turns.Clear();
        To = to;
        LastActivityUtc = now;
    }

    /// <summary>
    /// Atualiza o destino e o horário da última atividade.
    /// </summary>
    public void Touch(string to, DateTimeOffset now)
    {
        if (!string.IsNullOrWhiteSpace(to))
        {
            To = to;
        }

        LastActivityUtc = now;
    }

    /// <summary>
    /// Acrescenta um turno e renova o TTL.
    /// </summary>
    public void AddTurn(string role, string content, DateTimeOffset at)
    {
        lock (SyncRoot)
        {
            _turns.Add(new ConversationTurn(role, content, at));
            LastActivityUtc = at;
        }
    }
}
