using StreamDeck2Tizen.Core.Remote;

namespace StreamDeck2Tizen.Core.Tests.Remote;

public sealed class PairingResultTests
{
    [Fact]
    public void Paired_text_does_not_reveal_the_token() =>
        Assert.DoesNotContain("1234", new Paired("1234").ToString());
}
