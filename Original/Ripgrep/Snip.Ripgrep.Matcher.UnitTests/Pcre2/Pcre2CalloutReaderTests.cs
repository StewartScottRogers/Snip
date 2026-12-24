namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2CalloutReaderTests
{
    [TestMethod]
    [DataRow("", "a(?C)b", "ab", "<ab>")]
    [DataRow("", "(?C1)a", "ab", "<a>")]
    [DataRow("", "(?C255)a", "ab", "<a>")]
    [DataRow("", "(?C{x})a", "ab", "<a>")]
    [DataRow("", "(?C'x')a", "ab", "<a>")]
    [DataRow("", "(?C`x`)a", "ab", "<a>")]
    [DataRow("", "(?C\"x\")a", "ab", "<a>")]
    [DataRow("", "(?C^x^)a", "ab", "<a>")]
    [DataRow("", "(?C%x%)a", "ab", "<a>")]
    [DataRow("", "(?C#x#)a", "ab", "<a>")]
    [DataRow("", "(?C$x$)a", "ab", "<a>")]
    [DataRow("", "(?C{x}}y})a", "ab", "<a>")]
    public void Skip_Callout_MeansNothing(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?C", "a", "!7: missing closing parenthesis")]
    [DataRow("", "(?C256)", "a", "!9: number after (?C is greater than 255")]
    [DataRow("", "(?Cx)", "a", "!6: unrecognized string delimiter follows (?C")]
    [DataRow("", "(?C1x)", "a", "!7: closing parenthesis for (?C expected")]
    [DataRow("", "(?C{x)", "a", "!6: missing terminating delimiter for callout with string argument")]
    [DataRow("", "(?C'x", "a", "!6: missing terminating delimiter for callout with string argument")]
    [DataRow("", "(?C1", "a", "!8: missing closing parenthesis")]
    [DataRow("", "(?C{x}y", "a", "!9: closing parenthesis for (?C expected")]
    [DataRow("", "(?C1)*", "a", "!8: quantifier does not follow a repeatable item")]
    public void Skip_Fault_IsAtRgsOffset(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
