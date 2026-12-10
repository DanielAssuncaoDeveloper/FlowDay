using System.Collections.Concurrent;

namespace FlowDay.Agent.Cache;

public sealed class LidCache
{
    private readonly ConcurrentDictionary<string, LidEntry> _entries = new(StringComparer.Ordinal);

    public LidEntry GetOrAdd(string lid)
    {
        if (string.IsNullOrWhiteSpace(lid))
        {
            throw new ArgumentException("O @lid é obrigatório.", nameof(lid));
        }

        return _entries.GetOrAdd(lid, static value => new LidEntry(value));
    }
}

public sealed class LidEntry
{
    public LidEntry(string lid)
    {
        Lid = lid;
    }

    public string Lid { get; }
}
