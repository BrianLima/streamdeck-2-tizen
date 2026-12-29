using System.Net;

namespace StreamDeck2Tizen.Core.Power;

public sealed class PowerTransitionGuard(TimeProvider time)
{
    private readonly object gate = new();
    private readonly Dictionary<IPAddress, long> heldSince = new();

    public bool TryEnter(IPAddress tv)
    {
        lock (gate)
        {
            if (IsHeld(tv))
                return false;

            Hold(tv);
            return true;
        }
    }

    public void Renew(IPAddress tv)
    {
        lock (gate)
        {
            if (IsHeld(tv))
                Hold(tv);
        }
    }

    public void Release(IPAddress tv)
    {
        lock (gate)
            heldSince.Remove(tv);
    }

    private bool IsHeld(IPAddress tv) =>
        heldSince.TryGetValue(tv, out var since) && time.GetElapsedTime(since) < TvTimings.PowerTransitionGuard;

    private void Hold(IPAddress tv) => heldSince[tv] = time.GetTimestamp();
}
