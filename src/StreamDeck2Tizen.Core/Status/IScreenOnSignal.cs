namespace StreamDeck2Tizen.Core.Status;

public interface IScreenOnSignal
{
    Task<bool> IsScreenOnAsync(CancellationToken ct);
}
