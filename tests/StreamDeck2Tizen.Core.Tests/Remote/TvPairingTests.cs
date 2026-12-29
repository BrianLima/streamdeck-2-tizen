using System.Net;
using System.Net.WebSockets;
using Microsoft.Extensions.Time.Testing;
using StreamDeck2Tizen.Core.Remote;
using StreamDeck2Tizen.Core.Tests.Fakes;

namespace StreamDeck2Tizen.Core.Tests.Remote;

public sealed class TvPairingTests
{
    private static readonly IPAddress Tv = IPAddress.Parse("192.168.1.20");
    private static readonly TimeSpan OneTick = TimeSpan.FromTicks(1);

    private readonly FakeTimeProvider time = new();

    [Fact]
    public async Task Accepted_prompt_pairs_with_the_token_from_the_tv() =>
        await AssertResult(new Paired("777"), new ScriptedRemoteChannel(ChannelMessages.Connected("777")));

    [Fact]
    public async Task Connection_without_a_token_pairs_with_an_empty_token() =>
        await AssertResult(new Paired(""), new ScriptedRemoteChannel(ChannelMessages.ConnectedWithoutToken));

    [Fact]
    public async Task Connects_without_a_token()
    {
        var channel = new ScriptedRemoteChannel(ChannelMessages.Connected("777"));

        await Pair(channel);

        Assert.Equal(RemoteChannelUri.Build(Tv, TvRemote.ClientName, null), channel.ConnectedUri);
    }

    [Fact]
    public async Task Ignores_other_events_before_the_answer() =>
        await AssertResult(
            new Paired("777"),
            new ScriptedRemoteChannel(ChannelMessages.Ready, ChannelMessages.Connected("777")));

    [Fact]
    public async Task Refused_prompt_is_denied() =>
        await AssertResult(new Denied(), new ScriptedRemoteChannel(ChannelMessages.Unauthorized));

    [Fact]
    public async Task Prompt_timed_out_by_the_tv_is_unanswered() =>
        await AssertResult(new NoPromptAnswered(), new ScriptedRemoteChannel(ChannelMessages.TimedOut));

    [Fact]
    public async Task Connection_dropped_before_an_answer_is_unanswered() =>
        await AssertResult(
            new NoPromptAnswered(),
            new ScriptedRemoteChannel { FailureAfterLastMessage = new WebSocketException() });

    [Fact]
    public async Task Channel_closed_before_an_answer_is_unanswered() =>
        await AssertResult(
            new NoPromptAnswered(),
            new ScriptedRemoteChannel { FailureAfterLastMessage = new RemoteChannelClosedException() });

    [Fact]
    public async Task Failure_to_connect_means_the_tv_is_unreachable() =>
        await AssertResult(
            new PairingTvUnreachable(),
            new ScriptedRemoteChannel { ConnectFailure = new WebSocketException() });

    [Fact]
    public async Task Slow_connection_means_the_tv_is_unreachable() =>
        await AssertResultAfter(
            TvTimings.WebSocketConnectTimeout,
            new PairingTvUnreachable(),
            new ScriptedRemoteChannel { NeverConnects = true });

    [Fact]
    public async Task Prompt_without_any_answer_in_time_is_unanswered() =>
        await AssertResultAfter(
            TvTimings.PairingPromptTimeout,
            new NoPromptAnswered(),
            new ScriptedRemoteChannel(ChannelMessages.Ready));

    [Fact]
    public async Task Caller_cancellation_while_connecting_propagates() =>
        await AssertCallerCancellationPropagates(new ScriptedRemoteChannel { NeverConnects = true });

    [Fact]
    public async Task Caller_cancellation_while_the_prompt_is_open_propagates() =>
        await AssertCallerCancellationPropagates(new ScriptedRemoteChannel());

    [Fact]
    public async Task Failure_while_closing_does_not_lose_the_token() =>
        await AssertResult(
            new Paired("777"),
            new ScriptedRemoteChannel(ChannelMessages.Connected("777")) { DisposeFailure = new WebSocketException() });

    private Task<PairingResult> Pair(ScriptedRemoteChannel channel, CancellationToken ct = default) =>
        new TvPairing(_ => channel, time).PairAsync(Tv, ct);

    private async Task AssertResult(PairingResult expected, ScriptedRemoteChannel channel)
    {
        Assert.Equal(expected, await Pair(channel));
        Assert.True(channel.IsDisposed);
    }

    private async Task AssertResultAfter(TimeSpan timeout, PairingResult expected, ScriptedRemoteChannel channel)
    {
        var pairing = Pair(channel);
        time.Advance(timeout - OneTick);
        Assert.False(pairing.IsCompleted);

        time.Advance(OneTick);

        Assert.Equal(expected, await pairing);
        Assert.True(channel.IsDisposed);
    }

    private async Task AssertCallerCancellationPropagates(ScriptedRemoteChannel channel)
    {
        using var caller = new CancellationTokenSource();
        var pairing = Pair(channel, caller.Token);

        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pairing);
        Assert.True(channel.IsDisposed);
    }
}
