using System.Net;
using StreamDeck2Tizen.Core.Status;
using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Tests.Fakes;

/// <summary>Reports each state once, then repeats the last one.</summary>
public sealed class ScriptedStatusProbe(params TvPowerState[] states) : ITvStatusProbe
{
    public Action WhileProbing { get; init; } = () => { };

    public int Calls { get; private set; }

    public Task<TvPowerState> ProbeAsync(IPAddress tv, CancellationToken ct)
    {
        WhileProbing();
        var state = states[Math.Min(Calls, states.Length - 1)];
        Calls++;
        return Task.FromResult(state);
    }
}
