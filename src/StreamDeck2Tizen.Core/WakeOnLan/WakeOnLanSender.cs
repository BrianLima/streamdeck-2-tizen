using System.Net;
using System.Net.NetworkInformation;

namespace StreamDeck2Tizen.Core.WakeOnLan;

public interface IWakeOnLanSender
{
    Task WakeAsync(PhysicalAddress mac, CancellationToken ct);
}

public sealed class WakeOnLanSender(IDatagramSender sender) : IWakeOnLanSender
{
    public Task WakeAsync(PhysicalAddress mac, CancellationToken ct) =>
        sender.SendAsync(MagicPacket.Build(mac), new IPEndPoint(IPAddress.Broadcast, TvPorts.WakeOnLan), ct);
}
