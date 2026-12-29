using System.Text.Json;

namespace StreamDeck2Tizen.Core.Remote;

public static class ChannelEventParser
{
    private const string EventProperty = "event";
    private const string DataProperty = "data";
    private const string TokenProperty = "token";
    private const string ConnectEvent = "ms.channel.connect";
    private const string UnauthorizedEvent = "ms.channel.unauthorized";
    private const string TimeOutEvent = "ms.channel.timeOut";
    private const string NoEventName = "";

    public static ChannelEvent Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return Read(document.RootElement);
        }
        // System.Text.Json reports broken Unicode as ArgumentException or InvalidOperationException.
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException)
        {
            return new ChannelOther(NoEventName);
        }
    }

    private static ChannelEvent Read(JsonElement message) =>
        ReadEventName(message) switch
        {
            ConnectEvent => new ChannelConnected(ReadToken(message)),
            UnauthorizedEvent => new ChannelUnauthorized(),
            TimeOutEvent => new ChannelTimedOut(),
            var other => new ChannelOther(other)
        };

    private static string ReadEventName(JsonElement message) =>
        TryGetMember(message, EventProperty, out var name) && name.ValueKind == JsonValueKind.String
            ? name.GetString()!
            : NoEventName;

    private static string? ReadToken(JsonElement message) =>
        TryGetMember(message, DataProperty, out var data)
        && TryGetMember(data, TokenProperty, out var token)
        && token.ValueKind is JsonValueKind.String or JsonValueKind.Number
            ? token.ToString()
            : null;

    private static bool TryGetMember(JsonElement element, string name, out JsonElement member)
    {
        member = default;
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out member);
    }
}
