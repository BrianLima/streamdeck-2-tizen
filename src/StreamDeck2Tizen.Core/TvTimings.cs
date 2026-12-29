namespace StreamDeck2Tizen.Core;

public static class TvTimings
{
    public static readonly TimeSpan StatusProbeTimeout = TimeSpan.FromSeconds(1.5);
    public static readonly TimeSpan WebSocketConnectTimeout = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan WebSocketSendTimeout = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan WebSocketCloseTimeout = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan PairingPromptTimeout = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan PowerConfirmationInterval = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan PowerConfirmationWindow = TimeSpan.FromSeconds(8);
    public static readonly TimeSpan PowerTransitionGuard = TimeSpan.FromSeconds(15);

    // Wait before closing the socket so the TV processes the key.
    public static readonly TimeSpan KeyDeliveryGrace = TimeSpan.FromSeconds(0.2);
}
