using System.Text.Json;

namespace StreamDeck2Tizen.Core.Remote;

public static class RemoteKeyMessage
{
    public static string Build(string keyCode) => JsonSerializer.Serialize(new
    {
        method = "ms.remote.control",
        @params = new
        {
            Cmd = "Click",
            DataOfCmd = keyCode,
            Option = "false",
            TypeOfRemote = "SendRemoteKey"
        }
    });
}
