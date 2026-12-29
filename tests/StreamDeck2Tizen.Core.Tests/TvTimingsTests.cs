namespace StreamDeck2Tizen.Core.Tests;

public sealed class TvTimingsTests
{
    [Fact]
    public void Guard_outlasts_confirmation_window() =>
        Assert.True(TvTimings.PowerTransitionGuard > TvTimings.PowerConfirmationWindow);

    [Fact]
    public void Guard_outlasts_the_longest_single_attempt()
    {
        var longestAttempt = TvTimings.WebSocketConnectTimeout
            + TvTimings.WebSocketConnectTimeout
            + TvTimings.WebSocketSendTimeout
            + TvTimings.KeyDeliveryGrace
            + TvTimings.WebSocketCloseTimeout;

        Assert.True(TvTimings.PowerTransitionGuard > longestAttempt);
    }

    [Fact]
    public void Probe_timeout_is_shorter_than_confirmation_interval_times_two() =>
        Assert.True(TvTimings.StatusProbeTimeout < TvTimings.PowerConfirmationInterval * 2);
}
