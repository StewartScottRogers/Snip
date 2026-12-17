namespace Snip.Ripgrep.Searcher.Search;

[TestClass]
public sealed class SearchEncodingTests
{
    [TestMethod]
    [DataRow("auto", "auto")]
    [DataRow("none", "none")]
    [DataRow(" Latin1 ", "windows-1252")]
    [DataRow("UTF-16", "UTF-16LE")]
    [DataRow("utf8", "UTF-8")]
    [DataRow("sjis", "Shift_JIS")]
    public void FromLabel_KnownLabel_NamesItsEncoding(string label, string expected)
    {
        SearchEncoding encoding = SearchEncoding.FromLabel(label);

        Assert.AreEqual(expected, encoding.Name);
    }

    [TestMethod]
    [DataRow("bogus")]
    [DataRow("BoGuS")]
    [DataRow("replacement")]
    public void FromLabel_UnknownLabel_ThrowsRipgrepsErrorText(string label)
    {
        UnknownEncodingException thrown = Assert.ThrowsExactly<UnknownEncodingException>(() => SearchEncoding.FromLabel(label));

        Assert.AreEqual("grep config error: unknown encoding: " + label, thrown.ErrorText);
    }

    [TestMethod]
    public void FromLabel_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SearchEncoding.FromLabel(null!));
    }
}
