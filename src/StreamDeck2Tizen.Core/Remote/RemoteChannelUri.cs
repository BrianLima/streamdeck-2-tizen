using System.Net;
using System.Text;

namespace StreamDeck2Tizen.Core.Remote;

public static class RemoteChannelUri
{
    private const string ChannelPath = "/api/v2/channels/samsung.remote.control";

    public static Uri Build(IPAddress tv, string clientName, string? token)
    {
        var encodedName = Convert.ToBase64String(Encoding.UTF8.GetBytes(clientName));
        var tokenParameter = string.IsNullOrEmpty(token) ? "" : $"&token={Uri.EscapeDataString(token)}";

        return new UriBuilder(Uri.UriSchemeWss, tv.ToString(), TvPorts.SecureRemote, ChannelPath)
        {
            Query = $"name={encodedName}{tokenParameter}"
        }.Uri;
    }
}
