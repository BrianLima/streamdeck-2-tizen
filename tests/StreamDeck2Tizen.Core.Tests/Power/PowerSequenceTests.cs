using System.Net.Sockets;
using System.Net.WebSockets;
using Microsoft.Extensions.Time.Testing;
using StreamDeck2Tizen.Core.Power;
using StreamDeck2Tizen.Core.Remote;
using StreamDeck2Tizen.Core.Tests.Fakes;
using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Tests.Power;

// The fakes complete synchronously, so Advance runs the sequence up to its next wait before it returns.
public sealed class PowerSequenceTests
{
    private const string Token = "1234";
    private const string NoTokenIssued = "";
    private const int InitialProbe = 1;
    private const int ProbesPerWindow = 8;

    private static readonly TimeSpan OneTick = TimeSpan.FromTicks(1);
    private static readonly TvAddress Tv = TvAddress.Parse("192.168.1.20", "AA:BB:CC:DD:EE:FF", "Living room");
    private static readonly TvAddress TvWithoutMac = Tv with { Mac = null };
    private static readonly IPowerPolicy On = new PowerOnPolicy();
    private static readonly IPowerPolicy Off = new PowerOffPolicy();

    private readonly FakeTimeProvider time = new();
    private readonly FakeTvRemote remote = new();
    private readonly FakeWakeOnLan wakeOnLan = new();
    private readonly PowerTransitionGuard guard;

    public PowerSequenceTests() => guard = new PowerTransitionGuard(time);

    [Fact]
    public async Task On_does_nothing_when_the_tv_is_already_on()
    {
        var run = Run(On, new ScriptedStatusProbe(TvPowerState.On));

        await AssertFinishedAndReleased(PowerOutcome.AlreadyThere, run);
        AssertNothingSent();
    }

    [Theory]
    [InlineData(TvPowerState.Standby)]
    [InlineData(TvPowerState.Unreachable)]
    public async Task Off_does_nothing_when_the_tv_is_not_on(TvPowerState state)
    {
        var run = Run(Off, new ScriptedStatusProbe(state));

        await AssertFinishedAndReleased(PowerOutcome.AlreadyThere, run);
        AssertNothingSent();
    }

    [Fact]
    public async Task On_presses_the_power_key_and_waits_until_a_standby_tv_is_on()
    {
        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Standby, TvPowerState.Standby, TvPowerState.On));

        AdvanceIntervals(1);
        Assert.False(run.IsCompleted);

        AdvanceIntervals(1);
        await AssertFinishedAndReleased(PowerOutcome.Reached, run);
        Assert.Equal((Tv.Ip, Token, RemoteKeys.Power), Assert.Single(remote.Attempts));
        Assert.Empty(wakeOnLan.Attempts);
    }

    [Fact]
    public async Task Off_presses_the_power_key_and_waits_until_the_tv_is_off()
    {
        var run = Run(Off, new ScriptedStatusProbe(TvPowerState.On, TvPowerState.On, TvPowerState.Standby));

        AdvanceIntervals(2);

        await AssertFinishedAndReleased(PowerOutcome.Reached, run);
        Assert.Equal((Tv.Ip, Token, RemoteKeys.Power), Assert.Single(remote.Attempts));
    }

    [Fact]
    public async Task On_falls_back_to_wake_on_lan_when_the_power_key_does_not_work_within_the_window()
    {
        var standbyThroughTheWindow = Enumerable.Repeat(TvPowerState.Standby, InitialProbe + ProbesPerWindow);
        var run = Run(On, new ScriptedStatusProbe([.. standbyThroughTheWindow, TvPowerState.On]));

        AdvanceIntervals(ProbesPerWindow - 1);
        Assert.Empty(wakeOnLan.Attempts);

        AdvanceIntervals(1);
        Assert.Equal(Tv.Mac, Assert.Single(wakeOnLan.Attempts));

        AdvanceIntervals(1);
        await AssertFinishedAndReleased(PowerOutcome.Reached, run);
        Assert.Single(remote.Attempts);
    }

    [Fact]
    public async Task On_wakes_an_unreachable_tv_without_needing_a_token()
    {
        var probe = new ScriptedStatusProbe(TvPowerState.Unreachable, TvPowerState.Unreachable, TvPowerState.On);
        var run = Run(On, probe, token: null);

        AdvanceIntervals(2);

        await AssertFinishedAndReleased(PowerOutcome.Reached, run);
        Assert.Equal(Tv.Mac, Assert.Single(wakeOnLan.Attempts));
        Assert.Empty(remote.Attempts);
    }

    [Fact]
    public async Task On_times_out_when_neither_attempt_turns_the_tv_on()
    {
        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Standby));

        AdvanceIntervals(ProbesPerWindow + ProbesPerWindow);

        await AssertFinishedAndHeld(PowerOutcome.TimedOut, run);
        Assert.Single(remote.Attempts);
        Assert.Single(wakeOnLan.Attempts);
    }

    [Fact]
    public async Task On_cannot_wake_an_unreachable_tv_without_its_mac()
    {
        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Unreachable), TvWithoutMac);

        await AssertFinishedAndReleased(PowerOutcome.WakeOnLanUnavailable, run);
        AssertNothingSent();
    }

    [Fact]
    public async Task On_cannot_fall_back_to_wake_on_lan_without_the_mac()
    {
        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Standby), TvWithoutMac);

        AdvanceIntervals(ProbesPerWindow);

        await AssertFinishedAndHeld(PowerOutcome.WakeOnLanUnavailable, run);
        Assert.Single(remote.Attempts);
    }

    [Fact]
    public async Task On_wakes_the_tv_immediately_when_the_remote_cannot_reach_it()
    {
        remote.Failure = new TvUnreachableException();

        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Standby, TvPowerState.On));
        Assert.Single(wakeOnLan.Attempts);

        AdvanceIntervals(1);
        await AssertFinishedAndReleased(PowerOutcome.Reached, run);
    }

    [Fact]
    public async Task On_cannot_wake_a_tv_without_its_mac_when_the_remote_cannot_reach_it()
    {
        remote.Failure = new TvUnreachableException();

        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Standby), TvWithoutMac);

        await AssertFinishedAndReleased(PowerOutcome.WakeOnLanUnavailable, run);
    }

    [Fact]
    public async Task Off_reports_immediately_that_the_remote_cannot_reach_the_tv()
    {
        remote.Failure = new TvUnreachableException();

        var run = Run(Off, new ScriptedStatusProbe(TvPowerState.On));

        await AssertFinishedAndReleased(PowerOutcome.RemoteUnavailable, run);
        Assert.Empty(wakeOnLan.Attempts);
    }

    [Fact]
    public async Task Off_confirms_a_key_that_may_have_been_sent()
    {
        remote.Failure = TvUnreachableException.WhileSending(new WebSocketException());
        var run = Run(Off, new ScriptedStatusProbe(TvPowerState.On, TvPowerState.Standby));

        AdvanceIntervals(1);

        await AssertFinishedAndReleased(PowerOutcome.Reached, run);
    }

    [Fact]
    public async Task On_confirms_a_key_that_may_have_been_sent_before_falling_back()
    {
        remote.Failure = TvUnreachableException.WhileSending(new WebSocketException());
        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Standby));

        AdvanceIntervals(ProbesPerWindow - 1);
        Assert.Empty(wakeOnLan.Attempts);

        AdvanceIntervals(1);
        Assert.Single(wakeOnLan.Attempts);

        AdvanceIntervals(ProbesPerWindow);
        await AssertFinishedAndHeld(PowerOutcome.TimedOut, run);
    }

    [Fact]
    public async Task Off_needs_two_consecutive_unreachable_probes()
    {
        var run = Run(Off, new ScriptedStatusProbe(TvPowerState.On, TvPowerState.Unreachable));

        AdvanceIntervals(1);
        Assert.False(run.IsCompleted);

        AdvanceIntervals(1);
        await AssertFinishedAndReleased(PowerOutcome.Reached, run);
    }

    [Fact]
    public async Task Off_is_not_reached_when_the_tv_misses_single_probes()
    {
        var run = Run(Off, new ScriptedStatusProbe(
            TvPowerState.On, TvPowerState.Unreachable, TvPowerState.On, TvPowerState.Unreachable, TvPowerState.On));

        AdvanceIntervals(ProbesPerWindow);

        await AssertFinishedAndHeld(PowerOutcome.TimedOut, run);
    }

    [Fact]
    public async Task A_second_off_press_after_an_unconfirmed_one_cannot_turn_the_tv_back_on()
    {
        var first = Run(Off, new ScriptedStatusProbe(TvPowerState.On));
        AdvanceIntervals(ProbesPerWindow);
        Assert.Equal(PowerOutcome.TimedOut, await first);

        await AssertIgnored(Off);
        Assert.Single(remote.Attempts);

        time.Advance(TvTimings.PowerTransitionGuard);
        var afterTheGuardPeriod = Run(Off, new ScriptedStatusProbe(TvPowerState.On, TvPowerState.Standby));
        AdvanceIntervals(1);

        await AssertFinishedAndReleased(PowerOutcome.Reached, afterTheGuardPeriod);
        Assert.Equal(2, remote.Attempts.Count);
    }

    [Fact]
    public async Task Off_never_presses_the_power_key_twice()
    {
        var probe = new ScriptedStatusProbe(TvPowerState.On);
        var run = Run(Off, probe);

        AdvanceIntervals(ProbesPerWindow - 1);
        Assert.False(run.IsCompleted);

        AdvanceIntervals(1);
        await AssertFinishedAndHeld(PowerOutcome.TimedOut, run);
        Assert.Single(remote.Attempts);
        Assert.Equal(InitialProbe + ProbesPerWindow, probe.Calls);
    }

    [Fact]
    public async Task Time_spent_in_probes_counts_toward_the_confirmation_window()
    {
        const int slowProbesPerWindow = 4;
        var probe = new ScriptedStatusProbe(TvPowerState.On)
        {
            WhileProbing = () => time.Advance(TvTimings.StatusProbeTimeout)
        };
        var run = Run(Off, probe);

        AdvanceIntervals(slowProbesPerWindow);

        await AssertFinishedAndHeld(PowerOutcome.TimedOut, run);
        Assert.Equal(InitialProbe + slowProbesPerWindow, probe.Calls);
    }

    [Fact]
    public async Task Late_timers_do_not_cost_the_last_probe_of_the_window()
    {
        var lateInterval = TvTimings.PowerConfirmationInterval + TimeSpan.FromMilliseconds(15);
        var onUntilTheLastProbe = Enumerable.Repeat(TvPowerState.On, InitialProbe + ProbesPerWindow - 1);
        var run = Run(Off, new ScriptedStatusProbe([.. onUntilTheLastProbe, TvPowerState.Standby]));

        for (var probe = 0; probe < ProbesPerWindow; probe++)
        {
            time.Advance(lateInterval);
        }

        await AssertFinishedAndReleased(PowerOutcome.Reached, run);
    }

    [Theory]
    [MemberData(nameof(PowerKeyRuns))]
    public async Task Reports_a_tv_that_refuses_the_token(IPowerPolicy policy, TvPowerState state)
    {
        remote.Failure = new TvNotPairedException();

        var run = Run(policy, new ScriptedStatusProbe(state));

        await AssertFinishedAndReleased(PowerOutcome.NotPaired, run);
        Assert.Empty(wakeOnLan.Attempts);
    }

    [Theory]
    [MemberData(nameof(PowerKeyRuns))]
    public async Task Never_contacts_the_remote_without_a_token(IPowerPolicy policy, TvPowerState state)
    {
        var run = Run(policy, new ScriptedStatusProbe(state), token: null);

        await AssertFinishedAndReleased(PowerOutcome.NotPaired, run);
        AssertNothingSent();
    }

    [Fact]
    public async Task Accepts_an_empty_token_from_a_tv_that_issues_none()
    {
        var run = Run(Off, new ScriptedStatusProbe(TvPowerState.On, TvPowerState.Standby), token: NoTokenIssued);

        AdvanceIntervals(1);

        await AssertFinishedAndReleased(PowerOutcome.Reached, run);
        Assert.Equal(NoTokenIssued, Assert.Single(remote.Attempts).Token);
    }

    [Fact]
    public async Task Ignores_every_press_on_the_same_tv_until_the_first_run_ends()
    {
        var first = Run(On, new ScriptedStatusProbe(TvPowerState.Standby, TvPowerState.On));

        await AssertIgnored(Off);
        await AssertIgnored(Off);

        AdvanceIntervals(1);
        await AssertFinishedAndReleased(PowerOutcome.Reached, first);
        Assert.Single(remote.Attempts);
    }

    [Fact]
    public async Task Still_ignores_a_press_when_the_run_outlasts_the_guard_period()
    {
        var intervalsPerGuardPeriod = (int)(TvTimings.PowerTransitionGuard / TvTimings.PowerConfirmationInterval);
        var first = Run(On, new ScriptedStatusProbe(TvPowerState.Standby));

        AdvanceIntervals(intervalsPerGuardPeriod);

        Assert.Single(wakeOnLan.Attempts);
        Assert.False(first.IsCompleted);
        await AssertIgnored(Off);
    }

    [Fact]
    public async Task Renews_the_guard_before_an_attempt()
    {
        remote.WhileSending = () => time.Advance(TvTimings.PowerTransitionGuard - TvTimings.PowerConfirmationInterval);
        var slowProbe = new ScriptedStatusProbe(TvPowerState.Standby)
        {
            WhileProbing = () => time.Advance(TvTimings.StatusProbeTimeout)
        };

        var first = Run(On, slowProbe);

        Assert.False(first.IsCompleted);
        await AssertIgnored(Off);
    }

    [Fact]
    public async Task Renews_the_guard_before_each_confirmation_probe()
    {
        var confirmingTime = TvTimings.PowerConfirmationInterval * (ProbesPerWindow - 1);
        remote.WhileSending = () => time.Advance(TvTimings.PowerTransitionGuard - confirmingTime);
        var first = Run(Off, new ScriptedStatusProbe(TvPowerState.On));

        AdvanceIntervals(ProbesPerWindow - 1);

        Assert.False(first.IsCompleted);
        await AssertIgnored(On);
    }

    [Fact]
    public async Task Releases_the_guard_when_wake_on_lan_fails_and_no_key_was_sent()
    {
        wakeOnLan.Failure = new SocketException((int)SocketError.NetworkDown);

        await Assert.ThrowsAsync<SocketException>(() => Run(On, new ScriptedStatusProbe(TvPowerState.Unreachable)));

        AssertGuardReleased();
    }

    [Fact]
    public async Task Keeps_the_guard_when_wake_on_lan_fails_after_a_key()
    {
        wakeOnLan.Failure = new SocketException((int)SocketError.NetworkDown);
        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Standby));

        AdvanceIntervals(ProbesPerWindow);

        await Assert.ThrowsAsync<SocketException>(() => run);
        AssertGuardHeldForOnePeriod();
    }

    [Fact]
    public async Task Releases_the_guard_when_the_caller_cancels_before_anything_is_sent()
    {
        var probe = new ScriptedStatusProbe(TvPowerState.On)
        {
            WhileProbing = () => throw new OperationCanceledException()
        };

        await Assert.ThrowsAsync<OperationCanceledException>(() => Run(Off, probe));

        AssertGuardReleased();
    }

    [Fact]
    public async Task Keeps_the_guard_when_the_caller_cancels_the_power_key()
    {
        remote.Failure = new OperationCanceledException();

        await Assert.ThrowsAsync<OperationCanceledException>(() => Run(Off, new ScriptedStatusProbe(TvPowerState.On)));

        AssertGuardHeldForOnePeriod();
    }

    [Fact]
    public async Task Keeps_the_guard_when_the_caller_cancels_wake_on_lan()
    {
        wakeOnLan.Failure = new OperationCanceledException();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => Run(On, new ScriptedStatusProbe(TvPowerState.Unreachable)));

        AssertGuardHeldForOnePeriod();
    }

    [Fact]
    public async Task Keeps_the_guard_when_the_caller_cancels_the_confirmation()
    {
        using var caller = new CancellationTokenSource();
        var run = Run(Off, new ScriptedStatusProbe(TvPowerState.On), ct: caller.Token);
        time.Advance(TvTimings.PowerConfirmationInterval / 2);

        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        AssertGuardHeldForOnePeriod();
    }

    [Fact]
    public async Task Passes_the_callers_cancellation_token_to_every_collaborator()
    {
        using var caller = new CancellationTokenSource();
        var probe = new ScriptedStatusProbe(TvPowerState.Standby);
        var run = Run(On, probe, ct: caller.Token);

        AdvanceIntervals(ProbesPerWindow + ProbesPerWindow);

        await AssertFinishedAndHeld(PowerOutcome.TimedOut, run);
        Assert.All(probe.Tokens, token => Assert.Equal(caller.Token, token));
        Assert.Equal(caller.Token, remote.LastToken);
        Assert.Equal(caller.Token, wakeOnLan.LastToken);
    }

    public static TheoryData<IPowerPolicy, TvPowerState> PowerKeyRuns => new()
    {
        { On, TvPowerState.Standby },
        { Off, TvPowerState.On }
    };

    private Task<PowerOutcome> Run(
        IPowerPolicy policy,
        ScriptedStatusProbe probe,
        TvAddress? tv = null,
        string? token = Token,
        CancellationToken ct = default) =>
        new PowerSequence(probe, remote, wakeOnLan, guard, time).RunAsync(tv ?? Tv, token, policy, ct);

    private void AdvanceIntervals(int count)
    {
        for (var interval = 0; interval < count; interval++)
        {
            time.Advance(TvTimings.PowerConfirmationInterval);
        }
    }

    private async Task AssertFinishedAndReleased(PowerOutcome expected, Task<PowerOutcome> run)
    {
        await AssertFinished(expected, run);
        AssertGuardReleased();
    }

    private async Task AssertFinishedAndHeld(PowerOutcome expected, Task<PowerOutcome> run)
    {
        await AssertFinished(expected, run);
        AssertGuardHeldForOnePeriod();
    }

    private static async Task AssertFinished(PowerOutcome expected, Task<PowerOutcome> run)
    {
        Assert.True(run.IsCompleted);
        Assert.Equal(expected, await run);
    }

    private async Task AssertIgnored(IPowerPolicy policy)
    {
        var probe = new ScriptedStatusProbe(TvPowerState.On);

        var run = Run(policy, probe);

        Assert.True(run.IsCompleted);
        Assert.Equal(PowerOutcome.IgnoredWhileTransitioning, await run);
        Assert.Equal(0, probe.Calls);
    }

    private void AssertGuardReleased() => Assert.True(guard.TryEnter(Tv.Ip));

    private void AssertGuardHeldForOnePeriod()
    {
        time.Advance(TvTimings.PowerTransitionGuard - OneTick);
        Assert.False(guard.TryEnter(Tv.Ip));

        time.Advance(OneTick);
        AssertGuardReleased();
    }

    private void AssertNothingSent()
    {
        Assert.Empty(remote.Attempts);
        Assert.Empty(wakeOnLan.Attempts);
    }
}
