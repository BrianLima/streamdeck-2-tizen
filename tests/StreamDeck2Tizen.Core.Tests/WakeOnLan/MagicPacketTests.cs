using System.Net.NetworkInformation;
using StreamDeck2Tizen.Core.WakeOnLan;

namespace StreamDeck2Tizen.Core.Tests.WakeOnLan;

public sealed class MagicPacketTests
{
    private const int PacketLength = 102;
    private const int SyncLength = 6;
    private const int LastRepetitionStart = 96;

    private static readonly byte[] MacBytes = [0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0x01];

    private static readonly byte[] Packet = MagicPacket.Build(new PhysicalAddress(MacBytes));

    [Fact]
    public void Build_makes_a_packet_of_102_bytes() => Assert.Equal(PacketLength, Packet.Length);

    [Fact]
    public void Build_starts_with_six_sync_bytes() =>
        Assert.Equal(Enumerable.Repeat((byte)0xFF, SyncLength), Packet.Take(SyncLength));

    [Fact]
    public void Build_repeats_the_mac_from_first_to_last_slot()
    {
        Assert.Equal(MacBytes, Packet[SyncLength..(SyncLength + MacBytes.Length)]);
        Assert.Equal(MacBytes, Packet[LastRepetitionStart..PacketLength]);
    }
}
