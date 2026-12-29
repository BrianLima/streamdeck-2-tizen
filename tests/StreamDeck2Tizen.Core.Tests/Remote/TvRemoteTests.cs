using System.Net;
using System.Net.WebSockets;
using Microsoft.Extensions.Time.Testing;
using StreamDeck2Tizen.Core.Remote;
using StreamDeck2Tizen.Core.Tests.Fakes;

namespace StreamDeck2Tizen.Core.Tests.Remote;

public sealed class TvRemoteTests
{
    private const string Token = "1234";
    private const string Key = "KEY_MUTE";

    private static readonly IPAddress Tv = IPAddress.Parse("192.168.1.20");
    private static readonly TimeSpan OneTick = TimeSpan.FromTicks(1);

    private readonly FakeTimeProvider time = new();
    private IPAddress? openedFor;

    [Fact]
    public async Task Sends_the_key_over_a_channel_opened_with_the_token()
    {
        var channel = new ScriptedRemoteChannel(ChannelMessages.Connected(Token));

        await PressAndWaitOutTheGrace(channel);

        Assert.Equal(Tv, openedFor);
        Assert.Equal(RemoteChannelUri.Build(Tv, "StreamDeck2Tizen", Token), channel.ConnectedUri);
        Assert.Equal(RemoteKeyMessage.Build(Key), Assert.Single(channel.SentTexts));
    }

    [Fact]
    public async Task Ignores_other_events_before_the_connection_event()
    {
        var channel = new ScriptedRemoteChannel(ChannelMessages.Ready, ChannelMessages.Connected(Token));

        await PressAndWaitOutTheGrace(channel);

        Assert.Single(channel.SentTexts);
    }

    [Fact]
    public async Task Sends_nothing_before_the_connection_event()
    {
        var channel = new ScriptedRemoteChannel(ChannelMessages.Ready);

        var press = Press(channel);

        Assert.Empty(channel.SentTexts);
        time.Advance(TvTimings.WebSocketConnectTimeout);
        await Assert.ThrowsAsync<TvUnreachableException>(() => press);
    }

    [Fact]
    public async Task Keeps_the_channel_open_until_the_key_delivery_grace_has_passed()
    {
        var channel = new ScriptedRemoteChannel(ChannelMessages.Connected(Token));

        var press = Press(channel);
        time.Advance(TvTimings.KeyDeliveryGrace - OneTick);

        Assert.False(press.IsCompleted);
        Assert.False(channel.IsDisposed);

        time.Advance(OneTick);
        await press;

        Assert.True(channel.IsDisposed);
    }

    [Theory]
    [InlineData(ChannelMessages.Unauthorized)]
    [InlineData(ChannelMessages.TimedOut)]
    public async Task Refused_or_unanswered_connection_means_the_tv_is_not_paired(string answer)
    {
        var channel = new ScriptedRemoteChannel(answer);

        await Assert.ThrowsAsync<TvNotPairedException>(() => Press(channel));

        Assert.Empty(channel.SentTexts);
        Assert.True(channel.IsDisposed);
    }

    [Fact]
    public async Task Failure_to_connect_means_the_tv_is_unreachable()
    {
        var failure = new WebSocketException();

        await AssertUnreachableBecauseOf(failure, new ScriptedRemoteChannel { ConnectFailure = failure });
    }

    [Fact]
    public async Task Dropped_connection_before_an_answer_means_the_tv_is_unreachable()
    {
        var failure = new WebSocketException();

        await AssertUnreachableBecauseOf(
            failure, new ScriptedRemoteChannel(ChannelMessages.Ready) { FailureAfterLastMessage = failure });
    }

    [Fact]
    public async Task Closed_channel_before_an_answer_means_the_tv_is_unreachable()
    {
        var failure = new RemoteChannelClosedException();

        await AssertUnreachableBecauseOf(failure, new ScriptedRemoteChannel { FailureAfterLastMessage = failure });
    }

    [Fact]
    public async Task Failure_to_send_means_the_tv_is_unreachable()
    {
        var failure = new WebSocketException();

        await AssertUnreachableBecauseOf(
            failure, new ScriptedRemoteChannel(ChannelMessages.Connected(Token)) { SendFailure = failure });
    }

    [Fact]
    public async Task Slow_connection_means_the_tv_is_unreachable() =>
        await AssertUnreachableAfter(TvTimings.WebSocketConnectTimeout, new ScriptedRemoteChannel { NeverConnects = true });

    [Fact]
    public async Task Missing_answer_means_the_tv_is_unreachable() =>
        await AssertUnreachableAfter(TvTimings.WebSocketConnectTimeout, new ScriptedRemoteChannel(ChannelMessages.Ready));

    [Fact]
    public async Task Silent_tv_is_explained_differently_from_a_failed_connection()
    {
        var silent = Press(new ScriptedRemoteChannel(ChannelMessages.Ready));
        time.Advance(TvTimings.WebSocketConnectTimeout);
        var silence = await Assert.ThrowsAsync<TvUnreachableException>(() => silent);
        var failedConnection = await Assert.ThrowsAsync<TvUnreachableException>(
            () => Press(new ScriptedRemoteChannel { ConnectFailure = new WebSocketException() }));

        Assert.Contains("Allow prompt", silence.Message);
        Assert.DoesNotContain("Allow prompt", failedConnection.Message);
    }

    [Fact]
    public async Task Stuck_send_means_the_tv_is_unreachable() =>
        await AssertUnreachableAfter(
            TvTimings.WebSocketSendTimeout,
            new ScriptedRemoteChannel(ChannelMessages.Connected(Token)) { NeverFinishesSending = true });

    [Fact]
    public async Task Failure_to_connect_means_the_key_was_not_sent() =>
        Assert.False(await KeyMayHaveBeenSentAfter(
            TimeSpan.Zero, new ScriptedRemoteChannel { ConnectFailure = new WebSocketException() }));

    [Fact]
    public async Task Slow_connection_means_the_key_was_not_sent() =>
        Assert.False(await KeyMayHaveBeenSentAfter(
            TvTimings.WebSocketConnectTimeout, new ScriptedRemoteChannel { NeverConnects = true }));

    [Fact]
    public async Task Silent_tv_means_the_key_was_not_sent() =>
        Assert.False(await KeyMayHaveBeenSentAfter(
            TvTimings.WebSocketConnectTimeout, new ScriptedRemoteChannel(ChannelMessages.Ready)));

    [Fact]
    public async Task Failure_to_send_means_the_key_may_have_been_sent() =>
        Assert.True(await KeyMayHaveBeenSentAfter(
            TimeSpan.Zero,
            new ScriptedRemoteChannel(ChannelMessages.Connected(Token)) { SendFailure = new WebSocketException() }));

    [Fact]
    public async Task Stuck_send_means_the_key_may_have_been_sent() =>
        Assert.True(await KeyMayHaveBeenSentAfter(
            TvTimings.WebSocketSendTimeout,
            new ScriptedRemoteChannel(ChannelMessages.Connected(Token)) { NeverFinishesSending = true }));

    [Fact]
    public async Task Caller_cancellation_while_connecting_propagates() =>
        await AssertCallerCancellationPropagates(new ScriptedRemoteChannel { NeverConnects = true });

    [Fact]
    public async Task Caller_cancellation_while_waiting_for_an_answer_propagates() =>
        await AssertCallerCancellationPropagates(new ScriptedRemoteChannel());

    [Fact]
    public async Task Caller_cancellation_during_the_key_delivery_grace_propagates() =>
        await AssertCallerCancellationPropagates(new ScriptedRemoteChannel(ChannelMessages.Connected(Token)));

    [Fact]
    public async Task Caller_cancellation_surfacing_as_a_dropped_connection_propagates()
    {
        var channel = new ScriptedRemoteChannel { ConnectFailure = new WebSocketException() };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Press(channel, new CancellationToken(true)));

        Assert.True(channel.IsDisposed);
    }

    [Fact]
    public async Task Failure_while_closing_does_not_undo_a_sent_key()
    {
        var channel = new ScriptedRemoteChannel(ChannelMessages.Connected(Token))
        {
            DisposeFailure = new WebSocketException()
        };

        await PressAndWaitOutTheGrace(channel);

        Assert.Single(channel.SentTexts);
        Assert.True(channel.IsDisposed);
    }

    [Fact]
    public async Task Failure_while_closing_does_not_hide_that_the_tv_is_not_paired() =>
        await Assert.ThrowsAsync<TvNotPairedException>(() => Press(
            new ScriptedRemoteChannel(ChannelMessages.Unauthorized) { DisposeFailure = new WebSocketException() }));

    private Task Press(ScriptedRemoteChannel channel, CancellationToken ct = default)
    {
        var remote = new TvRemote(
            tv =>
            {
                openedFor = tv;
                return channel;
            },
            time);

        return remote.SendKeyAsync(Tv, Token, Key, ct);
    }

    private async Task PressAndWaitOutTheGrace(ScriptedRemoteChannel channel)
    {
        var press = Press(channel);
        time.Advance(TvTimings.KeyDeliveryGrace);
        await press;
    }

    private async Task<bool> KeyMayHaveBeenSentAfter(TimeSpan elapsed, ScriptedRemoteChannel channel)
    {
        var press = Press(channel);
        time.Advance(elapsed);

        return (await Assert.ThrowsAsync<TvUnreachableException>(() => press)).KeyMayHaveBeenSent;
    }

    private async Task AssertUnreachableBecauseOf(Exception failure, ScriptedRemoteChannel channel)
    {
        var unreachable = await Assert.ThrowsAsync<TvUnreachableException>(() => Press(channel));

        Assert.Same(failure, unreachable.InnerException);
        Assert.True(channel.IsDisposed);
    }

    private async Task AssertUnreachableAfter(TimeSpan timeout, ScriptedRemoteChannel channel)
    {
        var press = Press(channel);
        time.Advance(timeout - OneTick);
        Assert.False(press.IsCompleted);

        time.Advance(OneTick);

        await Assert.ThrowsAsync<TvUnreachableException>(() => press);
        Assert.True(channel.IsDisposed);
    }

    private async Task AssertCallerCancellationPropagates(ScriptedRemoteChannel channel)
    {
        using var caller = new CancellationTokenSource();
        var press = Press(channel, caller.Token);

        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => press);
        Assert.True(channel.IsDisposed);
    }
}
