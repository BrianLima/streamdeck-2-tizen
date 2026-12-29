using StreamDeck2Tizen.Core.Tv;

namespace StreamDeck2Tizen.Core.Tests.Tv;

public sealed class TvAddressTests
{
    private const string ValidIp = "192.168.1.20";
    private const string ValidMac = "AA:BB:CC:DD:EE:FF";

    [Fact]
    public void Parses_ipv4_and_colon_mac()
    {
        var address = TvAddress.Parse(ValidIp, ValidMac, "Living room");

        Assert.Equal(ValidIp, address.Ip.ToString());
        Assert.Equal("AABBCCDDEEFF", address.Mac!.ToString());
        Assert.Equal("Living room", address.DisplayName);
    }

    [Theory]
    [InlineData("aa-bb-cc-dd-ee-ff")]
    [InlineData("AABBCCDDEEFF")]
    [InlineData("aa:bb:cc:dd:ee:ff")]
    public void Accepts_mac_formats(string mac) =>
        Assert.Equal("AABBCCDDEEFF", TvAddress.Parse(ValidIp, mac, null).Mac!.ToString());

    [Fact]
    public void Blank_mac_is_allowed()
    {
        var address = TvAddress.Parse("10.0.0.5", "  ", null);

        Assert.Null(address.Mac);
        Assert.Equal("10.0.0.5", address.DisplayName);
    }

    [Fact]
    public void Trims_surrounding_whitespace_from_ip_and_mac()
    {
        var address = TvAddress.Parse($" {ValidIp}\t", $" {ValidMac}\r\n", "");

        Assert.Equal(ValidIp, address.Ip.ToString());
        Assert.Equal("AABBCCDDEEFF", address.Mac!.ToString());
        Assert.Equal(ValidIp, address.DisplayName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("tv.local")]
    [InlineData("300.1.1.1")]
    [InlineData("10")]
    [InlineData("::1")]
    public void Rejects_bad_ip(string? ip)
    {
        var error = Assert.Throws<ArgumentException>(() => TvAddress.Parse(ip, null, null));

        Assert.Equal("ip", error.ParamName);
        Assert.Contains(ValidIp, error.Message);
    }

    [Theory]
    [InlineData("192.168.001.010")]
    [InlineData("192.168.1.020")]
    [InlineData("010.0.0.5")]
    [InlineData("192.168.1.00")]
    [InlineData("0xC0.168.1.20")]
    public void Rejects_ip_parts_with_leading_zero(string ip)
    {
        var error = Assert.Throws<ArgumentException>(() => TvAddress.Parse(ip, null, null));

        Assert.Equal("ip", error.ParamName);
    }

    [Theory]
    [InlineData("AA:BB:CC")]
    [InlineData("ZZ:BB:CC:DD:EE:FF")]
    [InlineData("AA:BB:CC:DD:EE:FF:00:11")]
    public void Rejects_bad_mac(string mac)
    {
        var error = Assert.Throws<ArgumentException>(() => TvAddress.Parse(ValidIp, mac, null));

        Assert.Equal("mac", error.ParamName);
        Assert.Contains(ValidMac, error.Message);
    }
}
