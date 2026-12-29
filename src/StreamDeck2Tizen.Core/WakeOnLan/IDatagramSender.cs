using System.Net;

namespace StreamDeck2Tizen.Core.WakeOnLan;

public interface IDatagramSender
{
    Task SendAsync(byte[] payload, IPEndPoint target, CancellationToken ct);
}
