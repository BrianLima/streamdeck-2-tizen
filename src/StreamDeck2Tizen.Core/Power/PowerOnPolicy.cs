using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Power;

public sealed class PowerOnPolicy : IPowerPolicy
{
    public PowerCommand Decide(TvPowerState state) => state switch
    {
        TvPowerState.Standby => PowerCommand.SendPowerKey,
        TvPowerState.Unreachable => PowerCommand.SendWakeOnLan,
        _ => PowerCommand.DoNothing
    };

    public bool IsReached(TvPowerState state) => state == TvPowerState.On;

    public PowerCommand FallbackAfter(PowerCommand failed) =>
        failed == PowerCommand.SendPowerKey ? PowerCommand.SendWakeOnLan : PowerCommand.DoNothing;
}
