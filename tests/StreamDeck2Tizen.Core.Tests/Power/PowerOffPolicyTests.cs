using StreamDeck2Tizen.Core.Power;
using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Tests.Power;

public sealed class PowerOffPolicyTests
{
    private readonly PowerOffPolicy policy = new();

    [Theory]
    [InlineData(TvPowerState.On, PowerCommand.SendPowerKey)]
    [InlineData(TvPowerState.Standby, PowerCommand.DoNothing)]
    [InlineData(TvPowerState.Unreachable, PowerCommand.DoNothing)]
    public void Decides_the_command_for_a_state(TvPowerState state, PowerCommand expected) =>
        Assert.Equal(expected, policy.Decide(state));

    [Theory]
    [InlineData(TvPowerState.On, false)]
    [InlineData(TvPowerState.Standby, true)]
    [InlineData(TvPowerState.Unreachable, true)]
    public void Is_reached_when_the_tv_is_no_longer_on(TvPowerState state, bool expected) =>
        Assert.Equal(expected, policy.IsReached(state));

    [Theory]
    [InlineData(PowerCommand.SendPowerKey)]
    [InlineData(PowerCommand.SendWakeOnLan)]
    [InlineData(PowerCommand.DoNothing)]
    public void Never_falls_back(PowerCommand failed) =>
        Assert.Equal(PowerCommand.DoNothing, policy.FallbackAfter(failed));
}
