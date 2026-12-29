using StreamDeck2Tizen.Core.Remote;

namespace StreamDeck2Tizen.Core.Tests.Remote;

public sealed class ChannelEventParserTests
{
    [Theory]
    [InlineData("""{"event":"ms.channel.connect","data":{"token":"5555"}}""")]
    [InlineData("""{"event":"ms.channel.connect","data":{"token":5555}}""")]
    public void Reads_a_connection_with_its_token(string json) =>
        Assert.Equal(new ChannelConnected("5555"), ChannelEventParser.Parse(json));

    [Theory]
    [InlineData("""{"event":"ms.channel.connect"}""")]
    [InlineData("""{"event":"ms.channel.connect","data":null}""")]
    [InlineData("""{"event":"ms.channel.connect","data":"text"}""")]
    [InlineData("""{"event":"ms.channel.connect","data":{}}""")]
    [InlineData("""{"event":"ms.channel.connect","data":{"token":null}}""")]
    [InlineData("""{"event":"ms.channel.connect","data":{"token":{}}}""")]
    public void Reads_a_connection_without_a_token(string json) =>
        Assert.Equal(new ChannelConnected(null), ChannelEventParser.Parse(json));

    [Fact]
    public void Reads_a_refusal() =>
        Assert.Equal(new ChannelUnauthorized(), ChannelEventParser.Parse("""{"event":"ms.channel.unauthorized"}"""));

    [Fact]
    public void Reads_an_unanswered_prompt() =>
        Assert.Equal(new ChannelTimedOut(), ChannelEventParser.Parse("""{"event":"ms.channel.timeOut"}"""));

    [Fact]
    public void Names_any_other_event() =>
        Assert.Equal(
            new ChannelOther("ms.channel.ready"),
            ChannelEventParser.Parse("""{"event":"ms.channel.ready"}"""));

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"event":1}""")]
    [InlineData("""{"event":"\ud800"}""")]
    public void Treats_text_without_an_event_name_as_an_unnamed_event(string json) =>
        Assert.Equal(new ChannelOther(""), ChannelEventParser.Parse(json));
}
