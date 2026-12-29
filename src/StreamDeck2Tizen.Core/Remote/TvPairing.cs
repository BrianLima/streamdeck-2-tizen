using System.Net;

namespace StreamDeck2Tizen.Core.Remote;

public sealed class TvPairing(Func<IPAddress, IRemoteChannel> openChannel, TimeProvider time)
{
    private const string NoToken = "";

    public async Task<PairingResult> PairAsync(IPAddress tv, CancellationToken ct)
    {
        await using var channel = new TimeLimitedChannel(openChannel(tv), time);

        try
        {
            await channel.ConnectAsync(RemoteChannelUri.Build(tv, TvRemote.ClientName, token: null), ct);
        }
        catch (TvUnreachableException)
        {
            return new PairingTvUnreachable();
        }

        return await AwaitPromptAsync(channel, ct);
    }

    private static async Task<PairingResult> AwaitPromptAsync(TimeLimitedChannel channel, CancellationToken ct)
    {
        try
        {
            return await channel.WaitForAnswerAsync(TvTimings.PairingPromptTimeout, ct) switch
            {
                ChannelConnected connected => new Paired(connected.Token ?? NoToken),
                ChannelUnauthorized => new Denied(),
                _ => new NoPromptAnswered()
            };
        }
        catch (TvUnreachableException)
        {
            return new NoPromptAnswered();
        }
    }
}
