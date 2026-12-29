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
    private readonly PowerConfirmation confirmation = new(probe, time);

    public async Task<PowerOutcome> RunAsync(TvAddress tv, string? token, IPowerPolicy policy, CancellationToken ct)
    {
        if (!guard.TryEnter(tv.Ip))
        {
            return PowerOutcome.IgnoredWhileTransitioning;
        }

        using var hold = new TransitionHold(guard, tv.Ip);
        return await ReachAsync(tv, token, policy, hold, ct);
    }

    private async Task<PowerOutcome> ReachAsync(
        TvAddress tv, string? token, IPowerPolicy policy, TransitionHold hold, CancellationToken ct)
    {
        var command = policy.Decide(await probe.ProbeAsync(tv.Ip, ct));
        var outcome = PowerOutcome.AlreadyThere;

        for (; command != PowerCommand.DoNothing; command = policy.FallbackAfter(command))
        {
            hold.Renew();
            outcome = command == PowerCommand.SendPowerKey
                ? await PressPowerKeyAsync(tv, token, policy, hold, ct)
                : await WakeAsync(tv, policy, hold, ct);

            if (!AllowsFallback(outcome))
            {
                return outcome;
            }
        }

        return outcome;
    }

    private static bool AllowsFallback(PowerOutcome outcome) =>
        outcome is PowerOutcome.TimedOut or PowerOutcome.RemoteUnavailable;

    private async Task<PowerOutcome> PressPowerKeyAsync(
        TvAddress tv, string? token, IPowerPolicy policy, TransitionHold hold, CancellationToken ct)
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
        catch (TvUnreachableException e) when (!e.KeyMayHaveBeenSent)
        {
            return PowerOutcome.RemoteUnavailable;
        }
        catch (TvUnreachableException)
        {
            // The key may have arrived, so the TV's state decides.
        }
        catch
        {
            hold.CommandMayHaveBeenSent();
            throw;
        }

        return await ConfirmAsync(tv, policy, hold, ct);
    }

    private async Task<PowerOutcome> WakeAsync(
        TvAddress tv, IPowerPolicy policy, TransitionHold hold, CancellationToken ct)
    {
        if (tv.Mac is null)
        {
            return PowerOutcome.WakeOnLanUnavailable;
        }

        try
        {
            await wakeOnLan.WakeAsync(tv.Mac, ct);
        }
        catch (OperationCanceledException)
        {
            hold.CommandMayHaveBeenSent();
            throw;
        }

        return await ConfirmAsync(tv, policy, hold, ct);
    }

    private async Task<PowerOutcome> ConfirmAsync(
        TvAddress tv, IPowerPolicy policy, TransitionHold hold, CancellationToken ct)
    {
        hold.CommandMayHaveBeenSent();

        if (!await confirmation.WaitUntilReachedAsync(tv.Ip, policy, hold, ct))
        {
            return PowerOutcome.TimedOut;
        }

        hold.StateConfirmed();
        return PowerOutcome.Reached;
    }
}
