using StreamDeck2Tizen.Core.Status;

namespace StreamDeck2Tizen.Core.Tests.Status;

public sealed class AlwaysOnScreenSignalTests
{
    [Fact]
    public async Task Reports_the_screen_on() =>
        Assert.True(await new AlwaysOnScreenSignal().IsScreenOnAsync(CancellationToken.None));
}
