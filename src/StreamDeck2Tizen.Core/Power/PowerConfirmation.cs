using System.Net;
using StreamDeck2Tizen.Core.Status;
using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Power;

internal sealed class PowerConfirmation(ITvStatusProbe probe, TimeProvider time)
{
    public async Task<bool> WaitUntilReachedAsync(
        IPAddress tv, IPowerPolicy policy, TransitionHold hold, CancellationToken ct)
    {
        var started = time.GetTimestamp();
        TvPowerState? previous = null;

        for (var left = TimeLeft(started); left > TimeSpan.Zero; left = TimeLeft(started))
        {
            await Task.Delay(Shorter(left, TvTimings.PowerConfirmationInterval), time, ct);
            hold.Renew();
            var current = await probe.ProbeAsync(tv, ct);

            if (IsConclusive(current, previous) && policy.IsReached(current))
            {
                return true;
            }

            previous = current;
        }

        return false;
    }

    // A TV that is on can miss a single probe.
    private static bool IsConclusive(TvPowerState current, TvPowerState? previous) =>
        current != TvPowerState.Unreachable || previous == TvPowerState.Unreachable;

    private static TimeSpan Shorter(TimeSpan one, TimeSpan other) => one < other ? one : other;

    private TimeSpan TimeLeft(long started) => TvTimings.PowerConfirmationWindow - time.GetElapsedTime(started);
}
