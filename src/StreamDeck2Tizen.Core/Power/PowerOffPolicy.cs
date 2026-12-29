using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Power;

public sealed class PowerOffPolicy : IPowerPolicy
{
    public PowerCommand Decide(TvPowerState state) =>
        state == TvPowerState.On ? PowerCommand.SendPowerKey : PowerCommand.DoNothing;

    public bool IsReached(TvPowerState state) => state != TvPowerState.On;

    public PowerCommand FallbackAfter(PowerCommand failed) => PowerCommand.DoNothing;
}
