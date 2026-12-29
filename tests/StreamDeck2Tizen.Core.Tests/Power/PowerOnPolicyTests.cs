using StreamDeck2Tizen.Core.Power;
using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Tests.Power;

public sealed class PowerOnPolicyTests
{
    private readonly PowerOnPolicy policy = new();

    [Theory]
    [InlineData(TvPowerState.On, PowerCommand.DoNothing)]
    [InlineData(TvPowerState.Standby, PowerCommand.SendPowerKey)]
    [InlineData(TvPowerState.Unreachable, PowerCommand.SendWakeOnLan)]
    public void Decides_the_command_for_a_state(TvPowerState state, PowerCommand expected) =>
        Assert.Equal(expected, policy.Decide(state));

    [Theory]
    [InlineData(TvPowerState.On, true)]
    [InlineData(TvPowerState.Standby, false)]
    [InlineData(TvPowerState.Unreachable, false)]
    public void Is_reached_only_when_the_tv_is_on(TvPowerState state, bool expected) =>
        Assert.Equal(expected, policy.IsReached(state));

    [Theory]
    [InlineData(PowerCommand.SendPowerKey, PowerCommand.SendWakeOnLan)]
    [InlineData(PowerCommand.SendWakeOnLan, PowerCommand.DoNothing)]
    [InlineData(PowerCommand.DoNothing, PowerCommand.DoNothing)]
    public void Falls_back_to_wake_on_lan_only_after_the_power_key(PowerCommand failed, PowerCommand expected) =>
        Assert.Equal(expected, policy.FallbackAfter(failed));
}
