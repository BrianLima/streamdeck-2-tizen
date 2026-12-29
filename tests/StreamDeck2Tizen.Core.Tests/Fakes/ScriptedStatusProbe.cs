using System.Net;
using StreamDeck2Tizen.Core.Status;
using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Tests.Fakes;

/// <summary>Reports each state once, then repeats the last one.</summary>
public sealed class ScriptedStatusProbe(params TvPowerState[] states) : ITvStatusProbe
{
    private readonly List<CancellationToken> tokens = [];

    public Action WhileProbing { get; init; } = () => { };

    public int Calls => tokens.Count;

    public IReadOnlyList<CancellationToken> Tokens => tokens;

    public Task<TvPowerState> ProbeAsync(IPAddress tv, CancellationToken ct)
    {
        WhileProbing();
        var state = states[Math.Min(Calls, states.Length - 1)];
        tokens.Add(ct);
        return Task.FromResult(state);
    }
}
