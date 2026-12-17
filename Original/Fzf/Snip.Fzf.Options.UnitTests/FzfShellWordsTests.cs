namespace Snip.Fzf.Options;

[TestClass]
public sealed class FzfShellWordsTests
{
    [TestMethod]
    public void Split_QuotesAndEscapes_FollowShellRules()
    {
        IReadOnlyList<string> words = FzfShellWords.Split("  a\\ b 'c \\d\"' \"e 'f\" '' g\t\nh\\");

        CollectionAssert.AreEqual(new[] { "a b", "c \\d\"", "e 'f", string.Empty, "g", "h\\" }, words.ToArray());
    }

    [TestMethod]
    [DataRow("'a")]
    [DataRow("\"a\\")]
    public void Split_UnclosedQuote_Fails(string text) =>
        Assert.AreEqual("invalid command line string", Assert.ThrowsExactly<FzfOptionsException>(() => FzfShellWords.Split(text)).Message);
}
