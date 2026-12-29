using System.Net.WebSockets;

namespace StreamDeck2Tizen.Core.Remote;

internal sealed class TimeLimitedChannel(IRemoteChannel channel, TimeProvider time) : IAsyncDisposable
{
    public Task ConnectAsync(Uri uri, CancellationToken caller) =>
        WithinAsync(TvTimings.WebSocketConnectTimeout, ct => channel.ConnectAsync(uri, ct), caller);

    public async Task SendAsync(string text, CancellationToken caller)
    {
        try
        {
            await WithinAsync(TvTimings.WebSocketSendTimeout, ct => channel.SendAsync(text, ct), caller);
        }
        catch (TvUnreachableException e)
        {
            throw TvUnreachableException.WhileSending(e.InnerException);
        }
    }

    public async Task<ChannelEvent> WaitForAnswerAsync(TimeSpan limit, CancellationToken caller)
    {
        try
        {
            return await WithinAsync(limit, ReadAnswerAsync, caller);
        }
        catch (TvUnreachableException e) when (e.InnerException is OperationCanceledException timedOut)
        {
            throw TvUnreachableException.ConnectedButSilent(timedOut);
        }
    }

    // The exchange with the TV is already decided, so a messy goodbye must not change its result.
    public async ValueTask DisposeAsync()
    {
        try
        {
            await channel.DisposeAsync();
        }
        catch (Exception e) when (IsConnectionFailure(e))
        {
        }
    }

    private async Task<ChannelEvent> ReadAnswerAsync(CancellationToken ct)
    {
        ChannelEvent received;
        do
        {
            received = ChannelEventParser.Parse(await channel.ReceiveAsync(ct));
        }
        while (received is ChannelOther);

        return received;
    }

    private Task WithinAsync(TimeSpan limit, Func<CancellationToken, Task> exchange, CancellationToken caller) =>
        WithinAsync(
            limit,
            async ct =>
            {
                await exchange(ct);
                return true;
            },
            caller);

    private async Task<T> WithinAsync<T>(
        TimeSpan limit, Func<CancellationToken, Task<T>> exchange, CancellationToken caller)
    {
        using var timeout = new CancellationTokenSource(limit, time);
        using var limited = CancellationTokenSource.CreateLinkedTokenSource(caller, timeout.Token);

        try
        {
            return await exchange(limited.Token);
        }
        catch (Exception e) when (IsConnectionFailure(e))
        {
            caller.ThrowIfCancellationRequested();
            throw new TvUnreachableException(e);
        }
    }

    private static bool IsConnectionFailure(Exception e) =>
        e is WebSocketException or RemoteChannelClosedException or OperationCanceledException;
}
