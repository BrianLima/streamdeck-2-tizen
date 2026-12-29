using System.Net.WebSockets;

namespace StreamDeck2Tizen.Core.Remote;

/// <summary>
/// One connection to a TV. A connection that fails or drops surfaces as <see cref="WebSocketException"/>.
/// </summary>
public interface IRemoteChannel : IAsyncDisposable
{
    Task ConnectAsync(Uri uri, CancellationToken ct);

    Task SendAsync(string text, CancellationToken ct);

    /// <summary>Returns the next whole message.</summary>
    /// <exception cref="RemoteChannelClosedException">The TV closed the channel.</exception>
    Task<string> ReceiveAsync(CancellationToken ct);
}
