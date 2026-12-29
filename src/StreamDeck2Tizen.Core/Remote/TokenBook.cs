using System.Collections.Immutable;
using System.Net;

namespace StreamDeck2Tizen.Core.Remote;

public sealed class TokenBook
{
    private readonly ImmutableDictionary<string, string> tokensByAddress;

    private TokenBook(ImmutableDictionary<string, string> tokensByAddress) => this.tokensByAddress = tokensByAddress;

    public static TokenBook From(IReadOnlyDictionary<string, string>? entries) =>
        new(entries?.ToImmutableDictionary() ?? ImmutableDictionary<string, string>.Empty);

    public string? Find(IPAddress tv) => tokensByAddress.GetValueOrDefault(tv.ToString());

    public TokenBook With(IPAddress tv, string token) => new(tokensByAddress.SetItem(tv.ToString(), token));

    public IReadOnlyDictionary<string, string> ToDictionary() => tokensByAddress;
}
