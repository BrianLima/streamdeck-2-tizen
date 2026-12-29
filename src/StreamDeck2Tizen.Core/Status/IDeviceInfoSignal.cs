using System.Net;

namespace StreamDeck2Tizen.Core.Status;

public interface IDeviceInfoSignal
{
    Task<DeviceInfoReading> ReadAsync(IPAddress tv, CancellationToken ct);
}
