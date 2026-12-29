namespace StreamDeck2Tizen.Core.Tests.Fakes;

public static class ChannelMessages
{
    public const string Ready = """{"event":"ms.channel.ready"}""";
    public const string Unauthorized = """{"event":"ms.channel.unauthorized"}""";
    public const string TimedOut = """{"event":"ms.channel.timeOut"}""";
    public const string ConnectedWithoutToken = """{"event":"ms.channel.connect"}""";

    public static string Connected(string token) =>
        $$$"""{"event":"ms.channel.connect","data":{"token":"{{{token}}}"}}""";
}
