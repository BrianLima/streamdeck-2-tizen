namespace StreamDeck2Tizen.Core.Remote;

public abstract record ChannelEvent;

public sealed record ChannelConnected(string? Token) : ChannelEvent
{
    // The token controls the TV, so it stays out of logs.
    public override string ToString() => nameof(ChannelConnected);
}

public sealed record ChannelUnauthorized : ChannelEvent;

public sealed record ChannelTimedOut : ChannelEvent;

public sealed record ChannelOther(string EventName) : ChannelEvent;
