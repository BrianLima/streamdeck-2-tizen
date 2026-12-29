using StreamDeck2Tizen.Core.Status;

namespace StreamDeck2Tizen.Core.Tests.Fakes;

public sealed class FakeScreenOnSignal : IScreenOnSignal
{
    public bool IsScreenOn { get; set; }

    public int Calls { get; private set; }

    public Task<bool> IsScreenOnAsync(CancellationToken ct)
    {
        Calls++;
        return Task.FromResult(IsScreenOn);
    }
}
