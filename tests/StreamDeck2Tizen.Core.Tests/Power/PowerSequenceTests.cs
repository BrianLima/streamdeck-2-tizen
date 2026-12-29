using System.Net.Sockets;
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

        await AssertFinished(PowerOutcome.AlreadyThere, run);
        AssertNothingSent();
    }

    [Theory]
    [InlineData(TvPowerState.Standby)]
    [InlineData(TvPowerState.Unreachable)]
    public async Task Off_does_nothing_when_the_tv_is_not_on(TvPowerState state)
    {
        var run = Run(Off, new ScriptedStatusProbe(state));

        await AssertFinished(PowerOutcome.AlreadyThere, run);
        AssertNothingSent();
    }

    [Fact]
    public async Task On_presses_the_power_key_and_waits_until_a_standby_tv_is_on()
    {
        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Standby, TvPowerState.Standby, TvPowerState.On));

        AdvanceIntervals(1);
        Assert.False(run.IsCompleted);

        AdvanceIntervals(1);
        await AssertFinished(PowerOutcome.Reached, run);
        Assert.Equal((Tv.Ip, Token, RemoteKeys.Power), Assert.Single(remote.Attempts));
        Assert.Empty(wakeOnLan.Attempts);
    }

    [Fact]
    public async Task Off_presses_the_power_key_and_waits_until_the_tv_is_off()
    {
        var run = Run(Off, new ScriptedStatusProbe(TvPowerState.On, TvPowerState.On, TvPowerState.Standby));

        AdvanceIntervals(2);

        await AssertFinished(PowerOutcome.Reached, run);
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
        await AssertFinished(PowerOutcome.Reached, run);
        Assert.Single(remote.Attempts);
    }

    [Fact]
    public async Task On_wakes_an_unreachable_tv_without_needing_a_token()
    {
        var probe = new ScriptedStatusProbe(TvPowerState.Unreachable, TvPowerState.Unreachable, TvPowerState.On);
        var run = Run(On, probe, token: null);

        AdvanceIntervals(2);

        await AssertFinished(PowerOutcome.Reached, run);
        Assert.Equal(Tv.Mac, Assert.Single(wakeOnLan.Attempts));
        Assert.Empty(remote.Attempts);
    }

    [Fact]
    public async Task On_times_out_when_neither_attempt_turns_the_tv_on()
    {
        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Standby));

        AdvanceIntervals(ProbesPerWindow + ProbesPerWindow);

        await AssertFinished(PowerOutcome.TimedOut, run);
        Assert.Single(remote.Attempts);
        Assert.Single(wakeOnLan.Attempts);
    }

    [Fact]
    public async Task On_cannot_wake_an_unreachable_tv_without_its_mac()
    {
        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Unreachable), TvWithoutMac);

        await AssertFinished(PowerOutcome.WakeOnLanUnavailable, run);
        AssertNothingSent();
    }

    [Fact]
    public async Task On_cannot_fall_back_to_wake_on_lan_without_the_mac()
    {
        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Standby), TvWithoutMac);

        AdvanceIntervals(ProbesPerWindow);

        await AssertFinished(PowerOutcome.WakeOnLanUnavailable, run);
        Assert.Single(remote.Attempts);
    }

    [Fact]
    public async Task On_wakes_the_tv_immediately_when_the_remote_cannot_reach_it()
    {
        remote.Failure = new TvUnreachableException();

        var run = Run(On, new ScriptedStatusProbe(TvPowerState.Standby, TvPowerState.On));
        Assert.Single(wakeOnLan.Attempts);

        AdvanceIntervals(1);
        await AssertFinished(PowerOutcome.Reached, run);
    }

    [Fact]
    public async Task Off_times_out_immediately_when_the_remote_cannot_reach_the_tv()
    {
        remote.Failure = new TvUnreachableException();

        var run = Run(Off, new ScriptedStatusProbe(TvPowerState.On));

        await AssertFinished(PowerOutcome.TimedOut, run);
        Assert.Empty(wakeOnLan.Attempts);
    }

    [Fact]
    public async Task Off_never_presses_the_power_key_twice()
    {
        var probe = new ScriptedStatusProbe(TvPowerState.On);
        var run = Run(Off, probe);

        AdvanceIntervals(ProbesPerWindow - 1);
        Assert.False(run.IsCompleted);

        AdvanceIntervals(1);
        await AssertFinished(PowerOutcome.TimedOut, run);
        Assert.Single(remote.Attempts);
        Assert.Equal(InitialProbe + ProbesPerWindow, probe.Calls);
    }

    [Fact]
    public async Task Time_spent_in_probes_counts_toward_the_confirmation_window()
    {
        const int slowProbesPerWindow = 3;
        var probe = new ScriptedStatusProbe(TvPowerState.On)
        {
            WhileProbing = () => time.Advance(TvTimings.StatusProbeTimeout)
        };
        var run = Run(Off, probe);

        AdvanceIntervals(slowProbesPerWindow);

        await AssertFinished(PowerOutcome.TimedOut, run);
        Assert.Equal(InitialProbe + slowProbesPerWindow, probe.Calls);
    }

    [Theory]
    [MemberData(nameof(PowerKeyRuns))]
    public async Task Reports_a_tv_that_refuses_the_token(IPowerPolicy policy, TvPowerState state)
    {
        remote.Failure = new TvNotPairedException();

        var run = Run(policy, new ScriptedStatusProbe(state));

        await AssertFinished(PowerOutcome.NotPaired, run);
        Assert.Empty(wakeOnLan.Attempts);
    }

    [Theory]
    [MemberData(nameof(PowerKeyRuns))]
    public async Task Never_contacts_the_remote_without_a_token(IPowerPolicy policy, TvPowerState state)
    {
        var run = Run(policy, new ScriptedStatusProbe(state), token: null);

        await AssertFinished(PowerOutcome.NotPaired, run);
        AssertNothingSent();
    }

    [Fact]
    public async Task Accepts_an_empty_token_from_a_tv_that_issues_none()
    {
        var run = Run(Off, new ScriptedStatusProbe(TvPowerState.On, TvPowerState.Standby), token: NoTokenIssued);

        AdvanceIntervals(1);

        await AssertFinished(PowerOutcome.Reached, run);
        Assert.Equal(NoTokenIssued, Assert.Single(remote.Attempts).Token);
    }

    [Fact]
    public async Task Ignores_every_press_on_the_same_tv_until_the_first_run_ends()
    {
        var first = Run(On, new ScriptedStatusProbe(TvPowerState.Standby, TvPowerState.On));

        await AssertIgnored(Off);
        await AssertIgnored(Off);

        AdvanceIntervals(1);
        await AssertFinished(PowerOutcome.Reached, first);
        Assert.Single(remote.Attempts);
    }

    [Fact]
    public async Task Still_ignores_a_press_when_the_run_outlasts_the_guard_period()
    {
        var intervalsPerGuardPeriod = (int)(TvTimings.PowerTransitionGuard / TvTimings.PowerConfirmationInterval);
        var first = Run(On, new ScriptedStatusProbe(TvPowerState.Standby));

        AdvanceIntervals(intervalsPerGuardPeriod + 1);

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
        remote.WhileSending = () => time.Advance(TvTimings.WebSocketConnectTimeout);
        var first = Run(Off, new ScriptedStatusProbe(TvPowerState.On));

        AdvanceIntervals(ProbesPerWindow - 1);

        Assert.False(first.IsCompleted);
        await AssertIgnored(On);
    }

    [Fact]
    public async Task Releases_the_guard_when_wake_on_lan_fails()
    {
        wakeOnLan.Failure = new SocketException((int)SocketError.NetworkDown);

        await Assert.ThrowsAsync<SocketException>(() => Run(On, new ScriptedStatusProbe(TvPowerState.Unreachable)));

        AssertGuardReleased();
    }

    [Fact]
    public async Task Releases_the_guard_when_the_caller_cancels()
    {
        using var caller = new CancellationTokenSource();
        var run = Run(Off, new ScriptedStatusProbe(TvPowerState.On), ct: caller.Token);

        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        AssertGuardReleased();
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

    private async Task AssertFinished(PowerOutcome expected, Task<PowerOutcome> run)
    {
        Assert.True(run.IsCompleted);
        Assert.Equal(expected, await run);
        AssertGuardReleased();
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

    private void AssertNothingSent()
    {
        Assert.Empty(remote.Attempts);
        Assert.Empty(wakeOnLan.Attempts);
    }
}
