using System.Net;
using StreamDeck2Tizen.Core.Status;

namespace StreamDeck2Tizen.Core.Tests.Fakes;

public sealed class FakeDeviceInfoSignal : IDeviceInfoSignal
{
    public DeviceInfoReading Reading { get; set; }

    public int Calls { get; private set; }

    public IPAddress? LastTv { get; private set; }

    public CancellationToken LastToken { get; private set; }

    public Task<DeviceInfoReading> ReadAsync(IPAddress tv, CancellationToken ct)
    {
        Calls++;
        LastTv = tv;
        LastToken = ct;
        return Task.FromResult(Reading);
    }
}
