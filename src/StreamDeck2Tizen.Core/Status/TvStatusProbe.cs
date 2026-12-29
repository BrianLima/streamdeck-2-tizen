using System.Net;
using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Status;

public interface ITvStatusProbe
{
    Task<TvPowerState> ProbeAsync(IPAddress tv, CancellationToken ct);
}

public sealed class TvStatusProbe(IDeviceInfoSignal deviceInfo, IScreenOnSignal screenOn) : ITvStatusProbe
{
    public async Task<TvPowerState> ProbeAsync(IPAddress tv, CancellationToken ct) =>
        await deviceInfo.ReadAsync(tv, ct) switch
        {
            DeviceInfoReading.NoAnswer => TvPowerState.Unreachable,
            DeviceInfoReading.ReportsStandby => TvPowerState.Standby,
            _ => await screenOn.IsScreenOnAsync(ct) ? TvPowerState.On : TvPowerState.Standby
        };
}
