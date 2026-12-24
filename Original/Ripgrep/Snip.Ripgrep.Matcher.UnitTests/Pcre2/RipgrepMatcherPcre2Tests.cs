namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class RipgrepMatcherPcre2Tests
{
    [TestMethod]
    [DataRow("", "\\Ga|(?<!A)", "Aba xaab", "<><><><><a><a><>")]
    [DataRow("", "\\Gab|(?=ab)", "Aba xaab", "<>")]
    [DataRow("", "(?=ab)|\\Ga", "Aba xaab", "<>")]
    [DataRow("", "\\Ga|", "Aba xaab", "<><><a><><a><a><>")]
    public void FindCapturesFrom_SearchStartAfterAnEmptyMatch_IsOneCharacterOn(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
