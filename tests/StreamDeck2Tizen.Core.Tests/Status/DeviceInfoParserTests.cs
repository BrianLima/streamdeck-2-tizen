using StreamDeck2Tizen.Core.Status;

namespace StreamDeck2Tizen.Core.Tests.Status;

public sealed class DeviceInfoParserTests
{
    [Theory]
    [InlineData("""{"device":{"PowerState":"on"}}""")]
    [InlineData("""{"device":{"PowerState":"ON"}}""")]
    public void Reads_power_state_on(string body) =>
        Assert.Equal(DeviceInfoReading.ReportsOn, DeviceInfoParser.Parse(body));

    [Theory]
    [InlineData("""{"device":{"PowerState":"standby"}}""")]
    [InlineData("""{"device":{"PowerState":"Standby"}}""")]
    public void Reads_power_state_standby(string body) =>
        Assert.Equal(DeviceInfoReading.ReportsStandby, DeviceInfoParser.Parse(body));

    [Theory]
    [InlineData("")]
    [InlineData("<html>")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("\"x\"")]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("{}")]
    [InlineData("""{"device":{}}""")]
    [InlineData("""{"device":null}""")]
    [InlineData("""{"device":"on"}""")]
    [InlineData("""{"device":[]}""")]
    [InlineData("""{"device":{"PowerState":1}}""")]
    [InlineData("""{"device":{"PowerState":true}}""")]
    [InlineData("""{"device":{"PowerState":null}}""")]
    [InlineData("""{"device":{"PowerState":{}}}""")]
    [InlineData("""{"device":{"PowerState":"sleeping"}}""")]
    [InlineData("""{"device":{"powerstate":"on"}}""")]
    [InlineData("""{"Device":{"PowerState":"on"}}""")]
    [InlineData("""{"device":{"PowerState":"\ud800"}}""")]
    [InlineData("""{"device":{"\ud800":1}}""")]
    public void Answers_without_power_state_for_any_other_body(string body) =>
        Assert.Equal(DeviceInfoReading.AnswersWithoutPowerState, DeviceInfoParser.Parse(body));

    [Fact]
    public void Answers_without_power_state_for_text_that_is_not_valid_unicode() =>
        Assert.Equal(DeviceInfoReading.AnswersWithoutPowerState, DeviceInfoParser.Parse("\"\ud800\""));
}
