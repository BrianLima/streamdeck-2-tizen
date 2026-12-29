using System.Net;
using StreamDeck2Tizen.Core.Status;
using StreamDeck2Tizen.Core.Tests.Fakes;
using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Tests.Status;

public sealed class TvStatusProbeTests
{
    private static readonly IPAddress Tv = IPAddress.Parse("192.168.1.20");

    private readonly FakeDeviceInfoSignal deviceInfo = new();
    private readonly FakeScreenOnSignal screenOn = new();

    private Task<TvPowerState> Probe(CancellationToken ct = default) =>
        new TvStatusProbe(deviceInfo, screenOn).ProbeAsync(Tv, ct);

    [Theory]
    [InlineData(DeviceInfoReading.NoAnswer, true, TvPowerState.Unreachable)]
    [InlineData(DeviceInfoReading.NoAnswer, false, TvPowerState.Unreachable)]
    [InlineData(DeviceInfoReading.ReportsStandby, true, TvPowerState.Standby)]
    [InlineData(DeviceInfoReading.ReportsStandby, false, TvPowerState.Standby)]
    [InlineData(DeviceInfoReading.ReportsOn, true, TvPowerState.On)]
    [InlineData(DeviceInfoReading.ReportsOn, false, TvPowerState.Standby)]
    [InlineData(DeviceInfoReading.AnswersWithoutPowerState, true, TvPowerState.On)]
    [InlineData(DeviceInfoReading.AnswersWithoutPowerState, false, TvPowerState.Standby)]
    public async Task Combines_the_signals_into_a_power_state(
        DeviceInfoReading reading, bool isScreenOn, TvPowerState expected)
    {
        deviceInfo.Reading = reading;
        screenOn.IsScreenOn = isScreenOn;

        Assert.Equal(expected, await Probe());
    }

    [Theory]
    [InlineData(DeviceInfoReading.NoAnswer, 0)]
    [InlineData(DeviceInfoReading.ReportsStandby, 0)]
    [InlineData(DeviceInfoReading.ReportsOn, 1)]
    [InlineData(DeviceInfoReading.AnswersWithoutPowerState, 1)]
    public async Task Asks_the_screen_signal_only_when_the_tv_may_be_on(DeviceInfoReading reading, int expectedCalls)
    {
        deviceInfo.Reading = reading;

        await Probe();

        Assert.Equal(expectedCalls, screenOn.Calls);
    }

    [Fact]
    public async Task Passes_the_tv_address_and_caller_token_to_the_device_info_signal()
    {
        using var caller = new CancellationTokenSource();

        await Probe(caller.Token);

        Assert.Equal(1, deviceInfo.Calls);
        Assert.Equal(Tv, deviceInfo.LastTv);
        Assert.Equal(caller.Token, deviceInfo.LastToken);
    }
}
