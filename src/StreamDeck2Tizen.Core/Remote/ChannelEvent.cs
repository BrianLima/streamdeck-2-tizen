namespace StreamDeck2Tizen.Core.Remote;

public abstract record ChannelEvent;

public sealed record ChannelConnected(string? Token) : ChannelEvent;

public sealed record ChannelUnauthorized : ChannelEvent;

public sealed record ChannelTimedOut : ChannelEvent;

public sealed record ChannelOther(string EventName) : ChannelEvent;
