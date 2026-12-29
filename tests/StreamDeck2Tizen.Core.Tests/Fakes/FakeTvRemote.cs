using System.Net;
using StreamDeck2Tizen.Core.Remote;

namespace StreamDeck2Tizen.Core.Tests.Fakes;

public sealed class FakeTvRemote : ITvRemote
{
    private readonly List<(IPAddress Tv, string? Token, string KeyCode)> attempts = [];

    public Exception? Failure { get; set; }

    public Action WhileSending { get; set; } = () => { };

    public CancellationToken LastToken { get; private set; }

    public IReadOnlyList<(IPAddress Tv, string? Token, string KeyCode)> Attempts => attempts;

    public Task SendKeyAsync(IPAddress tv, string? token, string keyCode, CancellationToken ct)
    {
        attempts.Add((tv, token, keyCode));
        LastToken = ct;
        WhileSending();
        return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
    }
}
