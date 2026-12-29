using System.Net;
using System.Net.Security;
using System.Net.WebSockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace StreamDeck2Tizen.Core.Remote;

public sealed class ClientWebSocketChannel : IRemoteChannel
{
    private const int ReceiveBufferBytes = 4096;

    private readonly ClientWebSocket socket = new();
    private readonly IPAddress trustedTv;

    public ClientWebSocketChannel(IPAddress trustedTv)
    {
        this.trustedTv = trustedTv;
        socket.Options.Proxy = null;
        socket.Options.RemoteCertificateValidationCallback = IsTrusted;
    }

    public Task ConnectAsync(Uri uri, CancellationToken ct) => socket.ConnectAsync(uri, ct);

    public Task SendAsync(string text, CancellationToken ct) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, endOfMessage: true, ct);

    public async Task<string> ReceiveAsync(CancellationToken ct)
    {
        var buffer = new byte[ReceiveBufferBytes];
        using var message = new MemoryStream();
        ValueWebSocketReceiveResult fragment;
        do
        {
            fragment = await socket.ReceiveAsync(buffer.AsMemory(), ct);
            if (fragment.MessageType == WebSocketMessageType.Close)
            {
                throw new RemoteChannelClosedException();
            }

            message.Write(buffer, 0, fragment.Count);
        }
        while (!fragment.EndOfMessage);

        return Encoding.UTF8.GetString(message.ToArray());
    }

    public async ValueTask DisposeAsync()
    {
        using (socket)
        {
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                using var timeout = new CancellationTokenSource(TvTimings.WebSocketCloseTimeout);
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, statusDescription: null, timeout.Token);
            }
        }
    }

    // The TV signs its own certificate, so only the address it was reached at can vouch for it.
    private bool IsTrusted(object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors errors) =>
        errors == SslPolicyErrors.None
        || (sender is SslStream stream
            && IPAddress.TryParse(stream.TargetHostName, out var host)
            && host.Equals(trustedTv));
}
