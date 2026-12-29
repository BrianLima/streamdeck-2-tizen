namespace StreamDeck2Tizen.Core.Power;

public enum PowerOutcome
{
    AlreadyThere,
    Reached,
    IgnoredWhileTransitioning,
    TimedOut,
    NotPaired,
    WakeOnLanUnavailable,
    RemoteUnavailable
}
