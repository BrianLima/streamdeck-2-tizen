using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace StreamDeck2Tizen.Core.WakeOnLan;

// Windows sends a limited broadcast through only one adapter, possibly a virtual one,
// so the datagram is sent once from every local address.
public sealed class UdpBroadcastSender : IDatagramSender
{
    private const int AnyLocalPort = 0;

    public async Task SendAsync(byte[] payload, IPEndPoint target, CancellationToken ct)
    {
        var sent = false;
        SocketException? lastFailure = null;
        foreach (var local in LocalAddresses())
        {
            try
            {
                await SendFromAsync(local, payload, target, ct);
                sent = true;
            }
            catch (SocketException failure)
            {
                lastFailure = failure;
            }
        }

        if (!sent)
            throw lastFailure ?? new SocketException((int)SocketError.NetworkDown);
    }

    private static async Task SendFromAsync(IPAddress local, byte[] payload, IPEndPoint target, CancellationToken ct)
    {
        using var udp = new UdpClient(new IPEndPoint(local, AnyLocalPort)) { EnableBroadcast = true };
        await udp.SendAsync(payload, target, ct);
    }

    private static IEnumerable<IPAddress> LocalAddresses() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up
                          && adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
        .Select(unicast => unicast.Address)
        .Where(address => address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address));
}
