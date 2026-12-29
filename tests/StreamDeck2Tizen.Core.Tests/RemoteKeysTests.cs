namespace StreamDeck2Tizen.Core.Tests;

public sealed class RemoteKeysTests
{
    private const int OfferedKeys = 24;

    [Fact]
    public void Catalog_offers_every_key_once() =>
        Assert.Equal(OfferedKeys, RemoteKeys.Catalog.Select(key => key.Code).Distinct().Count());

    [Fact]
    public void Catalog_labels_are_distinct() =>
        Assert.Equal(OfferedKeys, RemoteKeys.Catalog.Select(key => key.Label).Distinct().Count());

    [Theory]
    [InlineData(RemoteKeys.Power, "Power")]
    [InlineData("KEY_RETURN", "Back")]
    [InlineData("KEY_HDMI4", "HDMI 4")]
    public void Catalog_pairs_codes_with_labels(string code, string label) =>
        Assert.Contains((code, label), RemoteKeys.Catalog);
}
