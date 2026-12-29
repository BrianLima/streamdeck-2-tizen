using System.Text.Json;
using StreamDeck2Tizen.Core.Remote;

namespace StreamDeck2Tizen.Core.Tests.Remote;

public sealed class RemoteKeyMessageTests
{
    [Fact]
    public void Clicks_the_given_key()
    {
        using var message = JsonDocument.Parse(RemoteKeyMessage.Build("KEY_MUTE"));
        var parameters = message.RootElement.GetProperty("params");

        Assert.Equal("ms.remote.control", message.RootElement.GetProperty("method").GetString());
        Assert.Equal("Click", parameters.GetProperty("Cmd").GetString());
        Assert.Equal("KEY_MUTE", parameters.GetProperty("DataOfCmd").GetString());
        Assert.Equal("false", parameters.GetProperty("Option").GetString());
        Assert.Equal("SendRemoteKey", parameters.GetProperty("TypeOfRemote").GetString());
    }
}
