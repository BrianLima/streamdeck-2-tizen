namespace StreamDeck2Tizen.Core.Status;

public sealed class AlwaysOnScreenSignal : IScreenOnSignal
{
    public Task<bool> IsScreenOnAsync(CancellationToken ct) => Task.FromResult(true);
}
