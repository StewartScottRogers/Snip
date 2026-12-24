namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2CompiledSizeRowsTests
{
    [TestMethod]
    [DataRow("", "(?(?=\\w)\\w|\\W)", "ab", "<a><b>")]
    public void Of_Condition_CountsItsClasses(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
