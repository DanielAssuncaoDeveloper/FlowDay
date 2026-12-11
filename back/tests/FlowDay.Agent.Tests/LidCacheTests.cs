using FlowDay.Agent.Cache;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace FlowDay.Agent.Tests;

public sealed class LidCacheTests
{
    /// <summary>
    /// O mesmo @lid retoma o histórico dentro do TTL.
    /// </summary>
    [Fact]
    public void SameLid_WithinTtl_ReusesHistory()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse("2026-12-11T12:00:00-03:00"));
        var cache = new LidCache(clock);

        var first = cache.GetOrCreate("a@lid", "a@lid");
        lock (first.SyncRoot)
        {
            first.AddTurn("user", "oi", clock.GetUtcNow());
        }

        clock.Advance(TimeSpan.FromMinutes(9));
        var second = cache.GetOrCreate("a@lid", "a@lid");

        Assert.Same(first, second);
        Assert.Single(second.Turns);
    }

    /// <summary>
    /// Após 10 minutos o histórico é descartado.
    /// </summary>
    [Fact]
    public void SameLid_AfterTtl_StartsFresh()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse("2026-12-11T12:00:00-03:00"));
        var cache = new LidCache(clock);

        var first = cache.GetOrCreate("a@lid", "a@lid");
        lock (first.SyncRoot)
        {
            first.AddTurn("user", "oi", clock.GetUtcNow());
        }

        clock.Advance(TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(1));
        var second = cache.GetOrCreate("a@lid", "a@lid");

        Assert.Empty(second.Turns);
    }

    /// <summary>
    /// @lid distintos ficam isolados.
    /// </summary>
    [Fact]
    public void DistinctLids_AreIsolated()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse("2026-12-11T12:00:00-03:00"));
        var cache = new LidCache(clock);

        var a = cache.GetOrCreate("a@lid", "a@lid");
        var b = cache.GetOrCreate("b@lid", "b@lid");
        lock (a.SyncRoot)
        {
            a.AddTurn("user", "a", clock.GetUtcNow());
        }

        Assert.Single(a.Turns);
        Assert.Empty(b.Turns);
    }
}
