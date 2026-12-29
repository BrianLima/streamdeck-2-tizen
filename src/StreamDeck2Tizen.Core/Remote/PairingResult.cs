namespace StreamDeck2Tizen.Core.Remote;

public abstract record PairingResult;

public sealed record Paired(string Token) : PairingResult;

public sealed record Denied : PairingResult;

public sealed record NoPromptAnswered : PairingResult;

public sealed record PairingTvUnreachable : PairingResult;
