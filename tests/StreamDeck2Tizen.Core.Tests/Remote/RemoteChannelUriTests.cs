using System.Net;
using StreamDeck2Tizen.Core.Remote;

namespace StreamDeck2Tizen.Core.Tests.Remote;

public sealed class RemoteChannelUriTests
{
    private const string ClientName = "StreamDeck2Tizen";
    private const string UriWithoutToken =
        "wss://192.168.1.20:8002/api/v2/channels/samsung.remote.control?name=U3RyZWFtRGVjazJUaXplbg==";

    private static readonly IPAddress Tv = IPAddress.Parse("192.168.1.20");

    [Fact]
    public void Carries_the_encoded_client_name_and_the_token() =>
        Assert.Equal($"{UriWithoutToken}&token=1234", RemoteChannelUri.Build(Tv, ClientName, "1234").AbsoluteUri);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Leaves_out_a_missing_token(string? token) =>
        Assert.Equal(UriWithoutToken, RemoteChannelUri.Build(Tv, ClientName, token).AbsoluteUri);

    [Fact]
    public void Escapes_the_token() =>
        Assert.Equal(
            $"{UriWithoutToken}&token=a%26b%3Dc%2Bd%23e%20f",
            RemoteChannelUri.Build(Tv, ClientName, "a&b=c+d#e f").AbsoluteUri);
}
