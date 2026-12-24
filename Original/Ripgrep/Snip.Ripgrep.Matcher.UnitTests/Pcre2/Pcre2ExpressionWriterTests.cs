namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2ExpressionWriterTests
{
    [TestMethod]
    [DataRow("", "(?>a+){2}", "aaa ab", "")]
    [DataRow("", "(?:a++){2}", "aaa ab", "")]
    [DataRow("", "(?:(?>a+)){2,}", "aaa ab", "")]
    [DataRow("", "(?:a++(?:)){2,}", "aaa ab", "")]
    [DataRow("", "(?>a+){1,2}b", "aaa ab", "<ab>")]
    [DataRow("", "(?:(?>a*)){3}b", "aaa ab", "<ab>")]
    [DataRow("", "(?>a{0,1})+b", "aaa ab", "<ab>")]
    [DataRow("", "(?>a){2}", "aaa ab", "<aa>")]
    [DataRow("", "(?:(a++)|b){2}", "aaa ab", "<ab>")]
    public void Write_RepeatedAtomicPart_GivesNothingBack(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?:|a|aab){0,2}b", "aabb", "<aabb>")]
    [DataRow("", "(?:|a|aab){1,2}b", "aabb", "<aabb>")]
    [DataRow("", "(?:|a|aab){2}b", "aabb", "<aabb>")]
    [DataRow("", "(?:|a|aab){2,4}b", "aabb", "<aabb>")]
    [DataRow("", "(?:|a|aab){0,3}+b", "aabb", "<b><b>")]
    [DataRow("", "(?:aab|a|){0,2}b", "aabb", "<aabb>")]
    [DataRow("", "(?:|a|aab)?b", "aabb", "<aabb>")]
    [DataRow("", "(?:|a|aab)*b", "aabb", "<aab><b>")]
    [DataRow("", "(?P<n>|(|\\PL\\pL)){,2}b", "aabb", "<b><b>")]
    [DataRow("", "((?:|a){0,2}|aab){0,2}b", "aabb", "<aab><b>")]
    [DataRow("", "(?<=(?:|a){0,2})b", "aabb", "<b><b>")]
    [DataRow("", "(?>|a){0,2}b", "aabb", "<b><b>")]
    public void Write_CountedRepetitionOfWhatCanMatchNothing_GoesOnAfterAnEmptyTurn(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
