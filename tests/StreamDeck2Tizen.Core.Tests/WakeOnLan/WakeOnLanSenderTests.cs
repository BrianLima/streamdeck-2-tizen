using System.Net;
using System.Net.NetworkInformation;
using StreamDeck2Tizen.Core.Tests.Fakes;
using StreamDeck2Tizen.Core.WakeOnLan;

namespace StreamDeck2Tizen.Core.Tests.WakeOnLan;

public sealed class WakeOnLanSenderTests
{
    private const int DiscardPort = 9;

    private static readonly PhysicalAddress Mac = new([0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0x01]);

    private readonly RecordingDatagramSender _datagrams = new();

    [Fact]
    public async Task WakeAsync_broadcasts_one_magic_packet_to_port_9()
    {
        await new WakeOnLanSender(_datagrams).WakeAsync(Mac, CancellationToken.None);

        var datagram = Assert.Single(_datagrams.Datagrams);
        Assert.Equal(new IPEndPoint(IPAddress.Broadcast, DiscardPort), datagram.Target);
        Assert.Equal(MagicPacket.Build(Mac), datagram.Payload);
    }

    [Fact]
    public async Task WakeAsync_passes_the_callers_token_to_the_datagram_sender()
    {
        using var cancellation = new CancellationTokenSource();

        await new WakeOnLanSender(_datagrams).WakeAsync(Mac, cancellation.Token);

        Assert.Equal(cancellation.Token, _datagrams.LastToken);
    }
}
