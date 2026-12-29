using System.Net;
using StreamDeck2Tizen.Core.Remote;
using StreamDeck2Tizen.Core.Status;
using StreamDeck2Tizen.Core.Tv;
using StreamDeck2Tizen.Core.WakeOnLan;

namespace StreamDeck2Tizen.Core.Power;

public sealed class PowerSequence(
    ITvStatusProbe probe,
    ITvRemote remote,
    IWakeOnLanSender wakeOnLan,
    PowerTransitionGuard guard,
    TimeProvider time)
{
    public async Task<PowerOutcome> RunAsync(TvAddress tv, string? token, IPowerPolicy policy, CancellationToken ct)
    {
        if (!guard.TryEnter(tv.Ip))
        {
            return PowerOutcome.IgnoredWhileTransitioning;
        }

        try
        {
            return await ReachAsync(tv, token, policy, ct);
        }
        finally
        {
            guard.Release(tv.Ip);
        }
    }

    private async Task<PowerOutcome> ReachAsync(TvAddress tv, string? token, IPowerPolicy policy, CancellationToken ct)
    {
        var command = policy.Decide(await probe.ProbeAsync(tv.Ip, ct));

        if (command == PowerCommand.DoNothing)
        {
            return PowerOutcome.AlreadyThere;
        }

        for (; command != PowerCommand.DoNothing; command = policy.FallbackAfter(command))
        {
            guard.Renew(tv.Ip);
            var outcome = command == PowerCommand.SendPowerKey
                ? await PressPowerKeyAsync(tv, token, policy, ct)
                : await WakeAsync(tv, policy, ct);

            if (outcome != PowerOutcome.TimedOut)
            {
                return outcome;
            }
        }

        return PowerOutcome.TimedOut;
    }

    private async Task<PowerOutcome> PressPowerKeyAsync(
        TvAddress tv, string? token, IPowerPolicy policy, CancellationToken ct)
    {
        // Connecting without a token would make the TV show its Allow prompt.
        if (token is null)
        {
            return PowerOutcome.NotPaired;
        }

        try
        {
            await remote.SendKeyAsync(tv.Ip, token, RemoteKeys.Power, ct);
        }
        catch (TvNotPairedException)
        {
            return PowerOutcome.NotPaired;
        }
        catch (TvUnreachableException)
        {
            return PowerOutcome.TimedOut;
        }

        return await ConfirmAsync(tv.Ip, policy, ct);
    }

    private async Task<PowerOutcome> WakeAsync(TvAddress tv, IPowerPolicy policy, CancellationToken ct)
    {
        if (tv.Mac is null)
        {
            return PowerOutcome.WakeOnLanUnavailable;
        }

        await wakeOnLan.WakeAsync(tv.Mac, ct);
        return await ConfirmAsync(tv.Ip, policy, ct);
    }

    private async Task<PowerOutcome> ConfirmAsync(IPAddress tv, IPowerPolicy policy, CancellationToken ct)
    {
        var attempted = time.GetTimestamp();

        while (HasTimeForAnotherProbe(attempted))
        {
            await Task.Delay(TvTimings.PowerConfirmationInterval, time, ct);
            guard.Renew(tv);

            if (policy.IsReached(await probe.ProbeAsync(tv, ct)))
            {
                return PowerOutcome.Reached;
            }
        }

        return PowerOutcome.TimedOut;
    }

    private bool HasTimeForAnotherProbe(long attempted) =>
        time.GetElapsedTime(attempted) + TvTimings.PowerConfirmationInterval <= TvTimings.PowerConfirmationWindow;
}
