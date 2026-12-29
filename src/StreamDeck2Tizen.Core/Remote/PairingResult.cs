namespace StreamDeck2Tizen.Core.Remote;

public abstract record PairingResult;

public sealed record Paired(string Token) : PairingResult
{
    // The token controls the TV, so it stays out of logs.
    public override string ToString() => nameof(Paired);
}

public sealed record Denied : PairingResult;

public sealed record NoPromptAnswered : PairingResult;

public sealed record PairingTvUnreachable : PairingResult;
