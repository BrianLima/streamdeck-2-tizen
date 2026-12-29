using System.Net.NetworkInformation;

namespace StreamDeck2Tizen.Core.WakeOnLan;

public static class MagicPacket
{
    private const int SyncStreamLength = 6;
    private const int MacRepetitions = 16;
    private const byte SyncByte = 0xFF;

    public static byte[] Build(PhysicalAddress mac)
    {
        var macBytes = mac.GetAddressBytes();
        return Enumerable.Repeat(SyncByte, SyncStreamLength)
            .Concat(Enumerable.Repeat(macBytes, MacRepetitions).SelectMany(bytes => bytes))
            .ToArray();
    }
}
