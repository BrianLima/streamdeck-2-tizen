using System.Net;

namespace StreamDeck2Tizen.Core.Remote;

public interface ITvRemote
{
    Task SendKeyAsync(IPAddress tv, string? token, string keyCode, CancellationToken ct);
}

public sealed class TvRemote(Func<IPAddress, IRemoteChannel> openChannel, TimeProvider time) : ITvRemote
{
    public const string ClientName = "StreamDeck2Tizen";

    public async Task SendKeyAsync(IPAddress tv, string? token, string keyCode, CancellationToken ct)
    {
        await using var channel = new TimeLimitedChannel(openChannel(tv), time);
        await channel.ConnectAsync(RemoteChannelUri.Build(tv, ClientName, token), ct);

        if (await channel.WaitForAnswerAsync(TvTimings.WebSocketConnectTimeout, ct) is not ChannelConnected)
        {
            throw new TvNotPairedException();
        }

        await channel.SendAsync(RemoteKeyMessage.Build(keyCode), ct);
        await Task.Delay(TvTimings.KeyDeliveryGrace, time, ct);
    }
}
