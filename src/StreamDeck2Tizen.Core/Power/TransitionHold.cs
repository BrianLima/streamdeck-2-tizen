using System.Net;

namespace StreamDeck2Tizen.Core.Power;

/// <summary>
/// One run's hold on the guard. When a sent command stays unconfirmed, the TV may still change late,
/// so the hold is left to expire instead of being released.
/// </summary>
internal sealed class TransitionHold(PowerTransitionGuard guard, IPAddress tv) : IDisposable
{
    private bool awaitsConfirmation;

    public void Renew() => guard.Renew(tv);

    public void CommandMayHaveBeenSent() => awaitsConfirmation = true;

    public void StateConfirmed() => awaitsConfirmation = false;

    public void Dispose()
    {
        if (awaitsConfirmation)
        {
            guard.Renew(tv);
        }
        else
        {
            guard.Release(tv);
        }
    }
}
