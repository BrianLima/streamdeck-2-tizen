using System.Net;
using Microsoft.Extensions.Time.Testing;
using StreamDeck2Tizen.Core.Power;

namespace StreamDeck2Tizen.Core.Tests.Power;

public sealed class PowerTransitionGuardTests
{
    private const int RacingCallers = 100;

    private static readonly IPAddress Tv = IPAddress.Parse("192.168.1.20");
    private static readonly IPAddress OtherTv = IPAddress.Parse("192.168.1.21");
    private static readonly TimeSpan AlmostExpired = TvTimings.PowerTransitionGuard - TimeSpan.FromTicks(1);
    private static readonly TimeSpan BeforeExpiry = TvTimings.PowerTransitionGuard - TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider time = new();
    private readonly PowerTransitionGuard guard;

    public PowerTransitionGuardTests() => guard = new PowerTransitionGuard(time);

    [Fact]
    public void Refuses_a_second_entry_for_the_same_tv()
    {
        Assert.True(guard.TryEnter(Tv));
        Assert.False(guard.TryEnter(IPAddress.Parse("192.168.1.20")));
    }

    [Fact]
    public void Guards_each_tv_separately()
    {
        guard.TryEnter(Tv);

        Assert.True(guard.TryEnter(OtherTv));
    }

    [Fact]
    public void Allows_entry_again_after_release()
    {
        guard.TryEnter(Tv);
        guard.Release(Tv);

        Assert.True(guard.TryEnter(Tv));
    }

    [Fact]
    public void Still_refuses_just_before_the_entry_expires()
    {
        guard.TryEnter(Tv);
        time.Advance(AlmostExpired);

        Assert.False(guard.TryEnter(Tv));
    }

    [Fact]
    public void Allows_entry_again_once_the_entry_expires()
    {
        guard.TryEnter(Tv);
        time.Advance(TvTimings.PowerTransitionGuard);

        Assert.True(guard.TryEnter(Tv));
    }

    [Fact]
    public void Renewing_restarts_the_guard_period()
    {
        guard.TryEnter(Tv);
        time.Advance(BeforeExpiry);
        guard.Renew(Tv);
        time.Advance(BeforeExpiry);

        Assert.False(guard.TryEnter(Tv));
    }

    [Fact]
    public void A_renewed_entry_expires_one_period_after_the_renewal()
    {
        guard.TryEnter(Tv);
        time.Advance(BeforeExpiry);
        guard.Renew(Tv);
        time.Advance(TvTimings.PowerTransitionGuard);

        Assert.True(guard.TryEnter(Tv));
    }

    [Fact]
    public void Renewing_a_tv_that_is_not_held_does_not_hold_it()
    {
        guard.Renew(Tv);

        Assert.True(guard.TryEnter(Tv));
    }

    [Fact]
    public void Renewing_an_expired_entry_does_not_hold_it_again()
    {
        guard.TryEnter(Tv);
        time.Advance(TvTimings.PowerTransitionGuard);
        guard.Renew(Tv);

        Assert.True(guard.TryEnter(Tv));
    }

    [Fact]
    public async Task Lets_exactly_one_of_many_racing_callers_enter()
    {
        var attempts = Enumerable.Range(0, RacingCallers)
            .Select(_ => Task.Run(() => guard.TryEnter(Tv)));

        var entered = await Task.WhenAll(attempts);
        var winners = entered.Where(won => won).ToList();

        Assert.Single(winners);
    }
}
