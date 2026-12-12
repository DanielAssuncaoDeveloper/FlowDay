using FlowDay.Agent.Conversation;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace FlowDay.Agent.Tests;

public sealed class MessageIdDedupTests
{
    /// <summary>
    /// O mesmo MessageId dentro do TTL não processa de novo.
    /// </summary>
    [Fact]
    public void TryMark_DuplicateWithinTtl_ReturnsFalse()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse("2026-12-11T12:00:00-03:00"));
        var dedup = new MessageIdDedup(clock);

        Assert.True(dedup.TryMark("msg-1"));
        Assert.False(dedup.TryMark("msg-1"));
    }

    /// <summary>
    /// MessageId vazio sempre processa.
    /// </summary>
    [Fact]
    public void TryMark_EmptyId_AlwaysTrue()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse("2026-12-11T12:00:00-03:00"));
        var dedup = new MessageIdDedup(clock);

        Assert.True(dedup.TryMark(null));
        Assert.True(dedup.TryMark(""));
        Assert.True(dedup.TryMark("   "));
    }

    /// <summary>
    /// Depois do TTL o mesmo id pode processar de novo.
    /// </summary>
    [Fact]
    public void TryMark_AfterTtl_ReturnsTrue()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse("2026-12-11T12:00:00-03:00"));
        var dedup = new MessageIdDedup(clock);

        Assert.True(dedup.TryMark("msg-1"));
        clock.Advance(TimeSpan.FromMinutes(11));
        Assert.True(dedup.TryMark("msg-1"));
    }
}
