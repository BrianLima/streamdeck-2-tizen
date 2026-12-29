using System.Net;
using StreamDeck2Tizen.Core.WakeOnLan;

namespace StreamDeck2Tizen.Core.Tests.Fakes;

public sealed class RecordingDatagramSender : IDatagramSender
{
    public List<(byte[] Payload, IPEndPoint Target)> Datagrams { get; } = [];

    public CancellationToken LastToken { get; private set; }

    public Task SendAsync(byte[] payload, IPEndPoint target, CancellationToken ct)
    {
        Datagrams.Add((payload, target));
        LastToken = ct;
        return Task.CompletedTask;
    }
}
