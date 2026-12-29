using StreamDeck2Tizen.Core.Remote;

namespace StreamDeck2Tizen.Core.Tests.Remote;

public sealed class ChannelEventTests
{
    [Fact]
    public void Connection_text_does_not_reveal_the_token() =>
        Assert.DoesNotContain("1234", new ChannelConnected("1234").ToString());
}
