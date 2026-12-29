using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Power;

public interface IPowerPolicy
{
    PowerCommand Decide(TvPowerState state);

    bool IsReached(TvPowerState state);

    PowerCommand FallbackAfter(PowerCommand failed);
}
