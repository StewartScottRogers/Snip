namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>The sizes at which rg 16.0.0 takes and refuses a pattern, measured with it.</summary>
[TestClass]
public sealed class Pcre2CompiledSizeTests
{
    [TestMethod]
    [DataRow("a", 32750, null)]
    [DataRow("a", 32800, "!32804: regular expression is too large")]
    [DataRow("a|", 12000, null)]
    [DataRow("(?=a)", 9000, "!45004: regular expression is too large")]
    public void Of_LongPattern_IsRefusedPastPcre2sLimit(string part, int times, string? expected) =>
        AssertRefusal(expected, string.Concat(Enumerable.Repeat(part, times)));

    [TestMethod]
    [DataRow("(?(?=a)a|b)", null)]
    [DataRow("(?:a){9000}", "!15: regular expression is too large")]
    [DataRow("(?:a){30000,}", "!17: regular expression is too large")]
    [DataRow("(a){0,5000}", "!15: regular expression is too large")]
    [DataRow("(a){0,3000}", null)]
    [DataRow("(?:(?:a{9}){9}){999}", "!24: regular expression is too large")]
    [DataRow("(?:a{65535}){65535}", "!23: regular expression is too large")]
    [DataRow("[a-z]{65535}", null)]
    [DataRow("(?:\\R\\1(?(1)\\b)()){5000}", "!28: regular expression is too large")]
    public void Of_CountedGroup_IsAsLargeAsItsCopies(string pattern, string? expected) => AssertRefusal(expected, pattern);

    // PCRE2 takes these; compiling them would take .NET minutes.
    [TestMethod]
    [DataRow("\\w", 3001)]
    [DataRow("\\b", 751)]
    [DataRow("(?(?=\\w)\\w|\\W)", 1001)]
    [DataRow("(?:\\w?){0,30}", 101)]
    public void Run_ThousandsOfLargeClasses_AreRefused(string part, int times) => AssertRefusal(
        $"!{(part.Length * times) + 4}: snip search does not support more than 3000 classes such as \\w in a pattern",
        string.Concat(Enumerable.Repeat(part, times)));

    [TestMethod]
    [DataRow(249, null)]
    [DataRow(250, "!253: parentheses are too deeply nested")]
    [DataRow(30000, "!253: parentheses are too deeply nested")]
    public void ReadInside_NestedGroups_AreRefusedPastPcre2sLimit(int depth, string? expected) =>
        AssertRefusal(expected, new string('(', depth) + "a" + new string(')', depth));

    private static void AssertRefusal(string? expected, string pattern)
    {
        string result = Pcre2Run.Of(string.Empty, pattern, "x");

        Assert.AreEqual(expected ?? string.Empty, result.StartsWith('!') ? result : string.Empty);
    }
}
