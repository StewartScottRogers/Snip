namespace Snip.Miller.Verbs.Contracts;

[TestClass]
public sealed class MillerRegexTests
{
    [TestMethod]
    [DataRow("^a", "ab", true)]
    [DataRow("^a", "AB", false)]
    [DataRow("\"^a\"", "ab", true)]
    [DataRow("\"^a\"i", "AB", true)]
    [DataRow("/^a/", "ab", true)]
    [DataRow("/^a/i", "AB", true)]
    [DataRow("\"a", "\"a", true)]
    [DataRow("/a", "/a", true)]
    [DataRow("/i", "x/i", true)]
    [DataRow("\"", "\"", true)]
    public void Compile_Pattern_DropsOuterDelimiters(string pattern, string text, bool expected) =>
        Assert.AreEqual(expected, MillerRegex.Compile("sub", pattern).IsMatch(text));

    [TestMethod]
    public void Compile_BadPattern_StopsWithMillersMessage()
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => MillerRegex.Compile("sort-within-records", "("));

        Assert.AreEqual("mlr sort-within-records: cannot compile regex [(]\n", exception.StandardErrorText);
    }
}
