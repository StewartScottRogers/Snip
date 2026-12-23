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
    [DataRow("(")]
    [DataRow("(?=a)", DisplayName = "a lookahead, which Go does not have")]
    public void Compile_BadPattern_StopsWithMillersMessage(string pattern)
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => MillerRegex.Compile("sort-within-records", pattern));

        Assert.AreEqual($"mlr sort-within-records: cannot compile regex [{pattern}]\n", exception.StandardErrorText);
    }

    [TestMethod]
    public void Compile_PatternThatInvitesBacktracking_StaysFast() =>
        Assert.IsFalse(MillerRegex.Compile("sub", "^(a+)+$").IsMatch(new string('a', 50_000) + "b"));
}
