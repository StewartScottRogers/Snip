namespace Snip.Ripgrep.Searcher.Search;

[TestClass]
public sealed class EncodingLabelsTests
{
    [TestMethod]
    public void Find_EveryLabel_HasADecoderUnlessUtf8()
    {
        List<string> undecodable = [.. EncodingLabels.Labels.Where(label => EncodingLabels.Find(label) is not { } found || (found.Encoding is null) != (found.Name == "UTF-8"))];

        Assert.IsEmpty(undecodable, string.Join(", ", undecodable));
    }

    [TestMethod]
    public void Find_UnknownLabel_ReturnsNull()
    {
        Assert.IsNull(EncodingLabels.Find("bogus"));
    }
}
