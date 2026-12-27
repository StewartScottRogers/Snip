using System.Text;
using System.Text.RegularExpressions;

namespace Snip.DotNetRegex;

/// <summary><see cref="LazyRepetitionRewriter"/>: what it writes another way, and what it leaves alone.</summary>
[TestClass]
public sealed class LazyRepetitionRewriterTests
{
    private const string True = @"(?=[\s\S]|\z)";
    private const string Most = "2147483646";

    [TestMethod]
    [DataRow("(?:a?)+?", "(?:(?:a?)" + True + "){1," + Most + "}?")]
    [DataRow("(?:a|)*?", "(?:(?:a|)" + True + "){0," + Most + "}?")]
    [DataRow("(?:|a){2,}?", "(?:(?:|a)" + True + "){2," + Most + "}?")]
    [DataRow("(?:a{0,2}b*){1,3}?", "(?:(?:a{0,2}b*)" + True + "){1,3}?")]
    [DataRow("(?:(?!a)b?)+?", "(?:(?:(?!a)b?)" + True + "){1," + Most + "}?")]
    [DataRow(@"(?:(?i)\b(?>a??))??", @"(?:(?:(?i)\b(?>a??))" + True + ")??")]
    [DataRow(@"(a)(?:\1)+?", @"(a)(?:(?:\1)" + True + "){1," + Most + "}?")]
    [DataRow(@"(?<n>a)(?:\k<n>)*?", @"(?<n>a)(?:(?:\k<n>)" + True + "){0," + Most + "}?")]
    [DataRow(@"(?:^$\A\z\Z\G\B)+?", @"(?:(?:^$\A\z\Z\G\B)" + True + "){1," + Most + "}?")]
    [DataRow("(a)(?:(?(1)b)){2,}?", "(a)(?:(?:(?(1)b))" + True + "){2," + Most + "}?")]
    [DataRow("(a)(?:(?(1)|c))+?", "(a)(?:(?:(?(1)|c))" + True + "){1," + Most + "}?")]
    [DataRow("(?:a*){2}?", "(?:(?:a*)" + True + "){2}?")]
    [DataRow("(?:(?:a*)+?)+?", "(?:(?:(?:(?:a*)" + True + "){1," + Most + "}?)" + True + "){1," + Most + "}?")]
    public void Rewrite_LazyRepetitionOfWhatMayBeEmpty_IsWrittenAnotherWay(string expression, string expected)
    {
        Assert.AreEqual(expected, LazyRepetitionRewriter.Rewrite(expression, RegexOptions.None));
    }

    [TestMethod]
    [DataRow("(?:ab)+?")]
    [DataRow("(?:a?b|c)*?")]
    [DataRow("(?:a?)+")]
    [DataRow("(?:a?)?")]
    [DataRow("a*?b+?c??d{0,3}?")]
    [DataRow("(a)(?:(?(1)b|c))+?")]
    [DataRow(@"(?:\d\.[)|*?])+?")]
    [DataRow("a|b")]
    public void Rewrite_OtherRepetition_StaysAsItIs(string expression)
    {
        Assert.AreEqual(expression, LazyRepetitionRewriter.Rewrite(expression, RegexOptions.None));
    }

    [TestMethod]
    [DataRow("(?:a?) + # c\n ?", "(?:(?:a?)  # c\n " + True + "){1," + Most + "}?")]
    [DataRow("a * # c\n ? b", "a * # c\n ? b")]
    [DataRow("(?:a?) + # c", "(?:a?) + # c")]
    public void Rewrite_UnderExtended_ReadsPastWhiteSpaceAndComments(string expression, string expected)
    {
        string rewritten = LazyRepetitionRewriter.Rewrite(expression, RegexOptions.IgnorePatternWhitespace);

        Assert.AreEqual(expected, rewritten);
    }

    [TestMethod]
    [DataRow("ab---cd", "(?>(?:-*)+?-)x", false)]
    [DataRow("ab---x", "(?>(?:-*)+?-)x", true)]
    [DataRow("ab---cd", "(?:-*)+?c", true)]
    public void Rewrite_PatternDotNetLosesCountIn_MatchesWithoutFailing(string text, string expression, bool expected)
    {
        Regex regex = new(LazyRepetitionRewriter.Rewrite(expression, RegexOptions.None));

        Assert.AreEqual(expected, regex.IsMatch(text));
    }

    [TestMethod]
    [DataRow("{2,}?", "x(?:a" + True + "){2," + Most + "}?")]
    [DataRow("??", "x(?:a" + True + ")??")]
    public void AppendRepetition_RewritesWhatStartsAtTheAtom(string quantifier, string expected)
    {
        StringBuilder pattern = new("xa");

        LazyRepetitionRewriter.AppendRepetition(pattern, 1, quantifier);

        Assert.AreEqual(expected, pattern.ToString());
    }
}
