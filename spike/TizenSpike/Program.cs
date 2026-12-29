using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

internal static class Program
{
    private const int SuccessExitCode = 0;
    private const int FailureExitCode = 1;

    private const string Usage = """
        Usage: dotnet run -- <command>
          info <ip>                       print the TV's device information
          pair <ip>                       ask the TV for a token (accept the prompt on the TV)
          key <ip> <token> <KEY_...>      press one remote key
          watch <ip> [rendererUrl]        print the TV's state every second (Ctrl+C stops)
          ssdp                            look for media renderers on the network
          wol <mac>                       send a Wake-on-LAN packet
        """;

    private static async Task<int> Main(string[] args)
    {
        try
        {
            var succeeded = args switch
            {
                ["info", var ip] => await TvStatus.PrintInfoAsync(Arguments.Ip(ip)),
                ["pair", var ip] => await TvRemote.PairAsync(Arguments.Ip(ip)),
                ["key", var ip, var token, var key] =>
                    await TvRemote.PressAsync(Arguments.Ip(ip), Arguments.Token(token), Arguments.Key(key)),
                ["watch", var ip] => await TvStatus.WatchAsync(Arguments.Ip(ip), null),
                ["watch", var ip, var url] => await TvStatus.WatchAsync(Arguments.Ip(ip), Arguments.HttpUrl(url)),
                ["ssdp"] => await Lan.SearchRenderersAsync(),
                ["wol", var mac] => await Lan.WakeAsync(Arguments.Mac(mac)),
                ["info" or "pair" or "key" or "watch" or "ssdp" or "wol", ..] =>
                    throw new ArgumentException($"Wrong number of arguments for '{args[0]}'. Run without arguments for usage."),
                _ => PrintUsage(),
            };
            return succeeded ? SuccessExitCode : FailureExitCode;
        }
        catch (ArgumentException error)
        {
            Console.WriteLine(error.Message);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Timed out waiting for the TV. Check the IP address and that the TV is on.");
        }
        catch (Exception error) when (error is HttpRequestException or WebSocketException or SocketException or IOException)
        {
            Console.WriteLine($"Network error: {error.Message} ({error.GetBaseException().Message})");
        }
        return FailureExitCode;
    }

    private static bool PrintUsage()
    {
        Console.WriteLine(Usage);
        return false;
    }
}

internal static class Arguments
{
    private const int Ipv4PartCount = 4;
    private const int MacByteCount = 6;

    public static string Ip(string text) =>
        text.Split('.').Length == Ipv4PartCount
        && IPAddress.TryParse(text, out var address)
        && address.AddressFamily == AddressFamily.InterNetwork
            ? address.ToString()
            : throw new ArgumentException($"'{text}' is not an IPv4 address such as 192.168.1.50.");

    public static string Token(string text) =>
        !string.IsNullOrWhiteSpace(text)
            ? text
            : throw new ArgumentException("The token is empty. Run 'pair <ip>' to get one.");

    public static string Key(string text) =>
        text.StartsWith("KEY_", StringComparison.Ordinal)
            ? text
            : throw new ArgumentException($"'{text}' is not a key name such as KEY_MUTE.");

    public static Uri HttpUrl(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttp
            ? url
            : throw new ArgumentException($"'{text}' is not an http:// URL.");

    public static byte[] Mac(string text)
    {
        var digits = text.Replace(":", "").Replace("-", "");
        return digits.Length == MacByteCount * 2 && digits.All(char.IsAsciiHexDigit)
            ? Convert.FromHexString(digits)
            : throw new ArgumentException($"'{text}' is not a MAC address such as AA:BB:CC:DD:EE:FF.");
    }
}

internal static class TvStatus
{
    private const int StatusPort = 8001;
    private static readonly TimeSpan InfoTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan WatchInterval = TimeSpan.FromSeconds(1);

    private static readonly HttpClient Http = new(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false })
    {
        Timeout = Timeout.InfiniteTimeSpan,
    };

    private static Uri InfoUrl(string ip) => new($"http://{ip}:{StatusPort}/api/v2/");

    public static async Task<bool> PrintInfoAsync(string ip)
    {
        using var timeout = new CancellationTokenSource(InfoTimeout);
        using var response = await Http.GetAsync(InfoUrl(ip), timeout.Token);
        if (!response.IsSuccessStatusCode)
            Console.WriteLine($"HTTP {(int)response.StatusCode}");
        Console.WriteLine(await response.Content.ReadAsStringAsync(timeout.Token));
        return response.IsSuccessStatusCode;
    }

    public static async Task<bool> WatchAsync(string ip, Uri? rendererUrl)
    {
        var samples = Channel.CreateUnbounded<Task<string>>();
        var sampling = SampleEveryIntervalAsync(samples.Writer, InfoUrl(ip), rendererUrl);
        await foreach (var sample in samples.Reader.ReadAllAsync())
            Console.WriteLine(await sample);
        await sampling;
        return true;
    }

    // Sampling does not wait for the previous answer, so a slow TV cannot stretch the interval.
    private static async Task SampleEveryIntervalAsync(ChannelWriter<Task<string>> samples, Uri infoUrl, Uri? rendererUrl)
    {
        using var timer = new PeriodicTimer(WatchInterval);
        do
        {
            samples.TryWrite(SampleAsync(infoUrl, rendererUrl));
        }
        while (await timer.WaitForNextTickAsync());
    }

    private static async Task<string> SampleAsync(Uri infoUrl, Uri? rendererUrl)
    {
        var time = DateTime.Now.ToString("HH:mm:ss");
        var api = ProbePowerStateAsync(infoUrl);
        var renderer = ProbeRendererAsync(rendererUrl);
        return $"{time}  api={await api}  renderer={await renderer}";
    }

    private static async Task<string> ProbePowerStateAsync(Uri url)
    {
        using var timeout = new CancellationTokenSource(ProbeTimeout);
        HttpResponseMessage response;
        try
        {
            response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException)
        {
            return "NO ANSWER";
        }

        using (response)
        {
            try
            {
                using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
                return Json.Text(body.RootElement, "device", "PowerState") ?? "no-field";
            }
            catch (Exception error) when (error is JsonException or HttpRequestException or OperationCanceledException
                                              or IOException or InvalidOperationException)
            {
                return "no-field";
            }
        }
    }

    private static async Task<string> ProbeRendererAsync(Uri? url)
    {
        if (url is null)
            return "-";

        using var timeout = new CancellationTokenSource(ProbeTimeout);
        try
        {
            using var response = await Http.GetAsync(url, timeout.Token);
            return response.IsSuccessStatusCode ? "up" : "down";
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException)
        {
            return "down";
        }
    }
}

internal static class Json
{
    public static string? Text(JsonElement element, params string[] path)
    {
        foreach (var name in path)
        {
            if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out element))
                return null;
        }
        return element.ValueKind is JsonValueKind.String or JsonValueKind.Number ? element.ToString() : null;
    }
}

internal sealed record TvMessage(string? Event, string? Token)
{
    public const string Connected = "ms.channel.connect";
    public const string Denied = "ms.channel.unauthorized";
    public const string Unanswered = "ms.channel.timeOut";

    public static TvMessage Parse(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            return new TvMessage(Json.Text(root, "event"), Json.Text(root, "data", "token"));
        }
        catch (JsonException)
        {
            return new TvMessage(null, null);
        }
    }

    public string? Problem => Event switch
    {
        Denied => "DENIED: the TV refused this device. Remove StreamDeck2Tizen from the TV's Device List, then pair again.",
        Unanswered => "NOT ANSWERED: the prompt on the TV timed out. Run pair again and choose Allow.",
        _ => null,
    };
}

internal sealed class TvSocket : IDisposable
{
    private const int RemotePort = 8002;
    private const string ClientName = "StreamDeck2Tizen";
    private const int ReceiveBufferBytes = 4096;
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);

    private readonly ClientWebSocket _socket = new();

    public static async Task<TvSocket> ConnectAsync(string ip, string? token)
    {
        var name = Convert.ToBase64String(Encoding.UTF8.GetBytes(ClientName));
        var url = $"wss://{ip}:{RemotePort}/api/v2/channels/samsung.remote.control?name={name}";
        if (token is not null)
            url += $"&token={Uri.EscapeDataString(token)}";

        var tv = new TvSocket();
        tv._socket.Options.Proxy = null;
        tv._socket.Options.RemoteCertificateValidationCallback = (sender, _, _, errors) =>
            errors == SslPolicyErrors.None || (sender is SslStream stream && stream.TargetHostName == ip);
        try
        {
            using var timeout = new CancellationTokenSource(ConnectTimeout);
            await tv._socket.ConnectAsync(new Uri(url), timeout.Token);
            return tv;
        }
        catch
        {
            tv.Dispose();
            throw;
        }
    }

    /// <summary>Returns null once the TV has closed the socket.</summary>
    public async Task<string?> ReceiveAsync(CancellationToken cancellation)
    {
        var buffer = new byte[ReceiveBufferBytes];
        using var message = new MemoryStream();
        ValueWebSocketReceiveResult part;
        do
        {
            part = await _socket.ReceiveAsync(buffer.AsMemory(), cancellation);
            if (part.MessageType == WebSocketMessageType.Close)
                return null;
            message.Write(buffer, 0, part.Count);
        }
        while (!part.EndOfMessage);
        return Encoding.UTF8.GetString(message.ToArray());
    }

    public Task SendAsync(string text, CancellationToken cancellation) =>
        _socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, cancellation);

    public Task CloseAsync(CancellationToken cancellation) =>
        _socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, cancellation);

    public void Dispose() => _socket.Dispose();
}

internal static class TvRemote
{
    private static readonly TimeSpan PairingListenTime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ChannelConnectTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan AfterClickDelay = TimeSpan.FromSeconds(0.2);
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(1);

    public static async Task<bool> PairAsync(string ip)
    {
        using var tv = await TvSocket.ConnectAsync(ip, null);
        Console.WriteLine($"Connected. Choose Allow on the TV. Listening for {PairingListenTime.TotalSeconds} s...");

        string? token = null;
        string? problem = null;
        var connected = false;
        using var deadline = new CancellationTokenSource(PairingListenTime);
        try
        {
            while (await tv.ReceiveAsync(deadline.Token) is { } text)
            {
                Console.WriteLine(text);
                var message = TvMessage.Parse(text);
                problem = message.Problem ?? problem;
                if (message.Event != TvMessage.Connected)
                    continue;
                connected = true;
                token = message.Token;
                if (token is not null)
                    Console.WriteLine($"TOKEN: {token}");
            }
            Console.WriteLine("The TV closed the connection.");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Finished listening.");
        }
        catch (WebSocketException)
        {
            Console.WriteLine("The TV dropped the connection.");
        }

        if (token is not null)
        {
            Console.WriteLine($"Paired. Your token is {token}");
            return true;
        }
        Console.WriteLine(problem ?? (connected
            ? "The TV connected but sent no token. Remove StreamDeck2Tizen from the TV's Device List, then pair again."
            : "NOT PAIRED: the TV never confirmed the connection. Run pair again and watch the TV for a prompt."));
        return false;
    }

    public static async Task<bool> PressAsync(string ip, string token, string key)
    {
        using var tv = await TvSocket.ConnectAsync(ip, token);
        if (!await WaitForChannelAsync(tv))
            return false;

        using var sendTimeout = new CancellationTokenSource(ChannelConnectTimeout);
        await tv.SendAsync(ClickMessage(key), sendTimeout.Token);
        Console.WriteLine($"Sent {key}.");

        using var listening = new CancellationTokenSource(AfterClickDelay + CloseTimeout);
        var remaining = PrintUntilClosedAsync(tv, listening.Token);
        await Task.Delay(AfterClickDelay);
        await CloseQuietlyAsync(tv);
        await remaining;
        return true;
    }

    private static async Task<bool> WaitForChannelAsync(TvSocket tv)
    {
        using var timeout = new CancellationTokenSource(ChannelConnectTimeout);
        try
        {
            while (await tv.ReceiveAsync(timeout.Token) is { } text)
            {
                Console.WriteLine(text);
                var message = TvMessage.Parse(text);
                if (message.Event == TvMessage.Connected)
                    return true;
                if (message.Problem is { } problem)
                {
                    Console.WriteLine(problem);
                    return false;
                }
            }
            Console.WriteLine($"Error: the TV closed the connection before {TvMessage.Connected}. Run pair again.");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"Error: no {TvMessage.Connected} within {ChannelConnectTimeout.TotalSeconds} s. "
                + "The token may be rejected; check the TV for a prompt, or run pair again.");
        }
        return false;
    }

    private static string ClickMessage(string key) => JsonSerializer.Serialize(new
    {
        method = "ms.remote.control",
        @params = new { Cmd = "Click", DataOfCmd = key, Option = "false", TypeOfRemote = "SendRemoteKey" },
    });

    // The key has already been sent, so a messy goodbye from the TV is not a failure.
    private static async Task PrintUntilClosedAsync(TvSocket tv, CancellationToken cancellation)
    {
        try
        {
            while (await tv.ReceiveAsync(cancellation) is { } text)
                Console.WriteLine(text);
        }
        catch (Exception error) when (error is OperationCanceledException or WebSocketException)
        {
        }
    }

    private static async Task CloseQuietlyAsync(TvSocket tv)
    {
        using var timeout = new CancellationTokenSource(CloseTimeout);
        try
        {
            await tv.CloseAsync(timeout.Token);
        }
        catch (Exception error) when (error is OperationCanceledException or WebSocketException)
        {
        }
    }
}

internal static class Lan
{
    private const string SsdpAddress = "239.255.255.250";
    private const int SsdpPort = 1900;
    private const int SsdpMaxWaitSeconds = 2;
    private const string RendererType = "urn:schemas-upnp-org:device:MediaRenderer:1";
    private static readonly TimeSpan SsdpListenTime = TimeSpan.FromSeconds(3);

    private const int WakeOnLanPort = 9;
    private const int MagicHeaderBytes = 6;
    private const byte MagicHeaderValue = 0xFF;
    private const int MagicMacRepeats = 16;

    private static List<IPAddress> LocalAddresses() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up
                          && adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
        .Select(unicast => unicast.Address)
        .Where(address => address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address))
        .ToList();

    public static async Task<bool> SearchRenderersAsync()
    {
        using var deadline = new CancellationTokenSource(SsdpListenTime);
        var responders = new HashSet<string>();
        await Task.WhenAll(LocalAddresses().Select(local => SearchFromAsync(local, responders, deadline.Token)));
        if (responders.Count == 0)
            Console.WriteLine("No media renderer answered.");
        return responders.Count > 0;
    }

    private static async Task SearchFromAsync(IPAddress local, HashSet<string> responders, CancellationToken deadline)
    {
        var search = Encoding.ASCII.GetBytes(
            "M-SEARCH * HTTP/1.1\r\n"
            + $"HOST: {SsdpAddress}:{SsdpPort}\r\n"
            + "MAN: \"ssdp:discover\"\r\n"
            + $"MX: {SsdpMaxWaitSeconds}\r\n"
            + $"ST: {RendererType}\r\n\r\n");
        try
        {
            using var udp = new UdpClient(new IPEndPoint(local, 0));
            udp.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastInterface, local.GetAddressBytes());
            await udp.SendAsync(search, new IPEndPoint(IPAddress.Parse(SsdpAddress), SsdpPort), deadline);
            Console.WriteLine($"Searching from {local}...");
            while (true)
            {
                var reply = await udp.ReceiveAsync(deadline);
                var line = $"{reply.RemoteEndPoint.Address}  LOCATION: {Location(reply.Buffer)}";
                lock (responders)
                {
                    if (responders.Add(line))
                        Console.WriteLine(line);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (SocketException error)
        {
            Console.WriteLine($"Skipped {local}: {error.Message}");
        }
    }

    private static string Location(byte[] reply)
    {
        const string header = "LOCATION:";
        return Encoding.UTF8.GetString(reply)
            .Split("\r\n")
            .Where(line => line.StartsWith(header, StringComparison.OrdinalIgnoreCase))
            .Select(line => line[header.Length..].Trim())
            .FirstOrDefault() ?? "(none)";
    }

    public static async Task<bool> WakeAsync(byte[] mac)
    {
        var packet = Enumerable.Repeat(MagicHeaderValue, MagicHeaderBytes)
            .Concat(Enumerable.Range(0, MagicMacRepeats).SelectMany(_ => mac))
            .ToArray();
        var sent = 0;
        foreach (var local in LocalAddresses())
        {
            try
            {
                using var udp = new UdpClient(new IPEndPoint(local, 0)) { EnableBroadcast = true };
                await udp.SendAsync(packet, new IPEndPoint(IPAddress.Broadcast, WakeOnLanPort));
                Console.WriteLine($"Magic packet sent from {local}.");
                sent++;
            }
            catch (SocketException error)
            {
                Console.WriteLine($"Could not send from {local}: {error.Message}");
            }
        }
        if (sent == 0)
            Console.WriteLine("No magic packet was sent: no usable network adapter.");
        return sent > 0;
    }
}
