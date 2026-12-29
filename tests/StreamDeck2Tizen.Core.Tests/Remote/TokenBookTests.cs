using System.Net;
using StreamDeck2Tizen.Core.Remote;

namespace StreamDeck2Tizen.Core.Tests.Remote;

public sealed class TokenBookTests
{
    private static readonly IPAddress Tv = IPAddress.Parse("192.168.1.20");
    private static readonly IPAddress OtherTv = IPAddress.Parse("192.168.1.21");

    [Fact]
    public void Finds_the_token_it_was_given() =>
        Assert.Equal("1234", TokenBook.From(null).With(Tv, "1234").Find(Tv));

    [Fact]
    public void Finds_nothing_when_built_from_nothing() => Assert.Null(TokenBook.From(null).Find(Tv));

    [Fact]
    public void Keeps_one_token_per_tv()
    {
        var book = TokenBook.From(null).With(Tv, "1234").With(OtherTv, "5678");

        Assert.Equal("1234", book.Find(Tv));
        Assert.Equal("5678", book.Find(OtherTv));
    }

    [Fact]
    public void Replaces_the_token_of_a_tv_paired_again() =>
        Assert.Equal("5678", TokenBook.From(null).With(Tv, "1234").With(Tv, "5678").Find(Tv));

    [Fact]
    public void Adding_a_token_leaves_the_original_unchanged()
    {
        var original = TokenBook.From(null);

        original.With(Tv, "1234");

        Assert.Null(original.Find(Tv));
    }

    [Fact]
    public void Later_changes_to_the_source_entries_do_not_reach_the_book()
    {
        var entries = new Dictionary<string, string> { ["192.168.1.20"] = "1234" };
        var book = TokenBook.From(entries);

        entries.Clear();

        Assert.Equal("1234", book.Find(Tv));
    }

    [Fact]
    public void Round_trips_through_a_dictionary_keyed_by_address()
    {
        var entries = TokenBook.From(null).With(Tv, "1234").ToDictionary();

        Assert.Equal("1234", entries["192.168.1.20"]);
        Assert.Equal("1234", TokenBook.From(entries).Find(Tv));
    }
}
