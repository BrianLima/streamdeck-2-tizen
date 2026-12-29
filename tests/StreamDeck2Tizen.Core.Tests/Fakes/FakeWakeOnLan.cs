using System.Net.NetworkInformation;
using StreamDeck2Tizen.Core.WakeOnLan;

namespace StreamDeck2Tizen.Core.Tests.Fakes;

public sealed class FakeWakeOnLan : IWakeOnLanSender
{
    private readonly List<PhysicalAddress> attempts = [];

    public Exception? Failure { get; set; }

    public CancellationToken LastToken { get; private set; }

    public IReadOnlyList<PhysicalAddress> Attempts => attempts;

    public Task WakeAsync(PhysicalAddress mac, CancellationToken ct)
    {
        attempts.Add(mac);
        LastToken = ct;
        return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
    }
}
