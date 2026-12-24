using System.Text.RegularExpressions;
using Snip.Globset;
using Snip.RustRegex;

namespace Snip.Fd.Filters.UnitTests;

[TestClass]
public sealed class NamePatternTests
{
    [TestMethod]
    [DataRow("main", "Main.RS", true)]
    [DataRow("Main", "Main.RS", true)]
    [DataRow("Main", "main.rs", false)]
    [DataRow("^lib\\.rs$", "lib.rs", true)]
    [DataRow("^lib\\.rs$", "xlib.rs", false)]
    [DataRow("zzz", "main.rs", false)]
    [DataRow("", "anything", true)]
    [DataRow("ABC|x", "x.rs", true)]
    [DataRow("(?i)abc", "ABC", true)]
    [DataRow("\\D", "ABC", true)]
    [DataRow("(?P<Name>abc)", "ABC", true)]
    public void IsMatch_RegexWithSmartCase_MatchesAnywhereInName(string pattern, string name, bool expected)
    {
        NamePattern namePattern = NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart);

        Assert.AreEqual(expected, namePattern.IsMatch(name));
        Assert.AreEqual(pattern, namePattern.Pattern);
    }

    [TestMethod]
    public void IsMatch_CaseSensitive_KeepsCaseOfLowercasePattern()
    {
        Assert.IsFalse(NamePattern.Create("main", PatternSyntax.Regex, CaseMode.Sensitive).IsMatch("Main.RS"));
    }

    [TestMethod]
    public void IsMatch_CaseInsensitive_IgnoresCaseOfUppercasePattern()
    {
        Assert.IsTrue(NamePattern.Create("MAIN", PatternSyntax.Regex, CaseMode.Insensitive).IsMatch("Main.RS"));
    }

    [TestMethod]
    [DataRow("*.rs", "Main.RS", true)]
    [DataRow("*.RS", "Main.RS", true)]
    [DataRow("*.RS", "main.rs", false)]
    [DataRow("main", "main.rs", false)]
    [DataRow("a*", "ABC", true)]
    [DataRow("A*", "a.d", false)]
    [DataRow("{a,x}.*", "x.rs", true)]
    public void IsMatch_Glob_MatchesWholeNameWithSmartCase(string pattern, string name, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.Glob, CaseMode.Smart).IsMatch(name));
    }

    [TestMethod]
    public void Create_InvalidGlob_ThrowsGlobSyntaxException()
    {
        Assert.ThrowsExactly<GlobSyntaxException>(() => NamePattern.Create("[", PatternSyntax.Glob, CaseMode.Smart));
    }

    [TestMethod]
    [DataRow("a.b", "a.b", true)]
    [DataRow("a.b", "axb", false)]
    [DataRow("(", "x(y", true)]
    public void IsMatch_FixedString_MatchesLiteralText(string pattern, string name, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.FixedString, CaseMode.Smart).IsMatch(name));
    }

    // Measured with the pinned fd 10.5.2 on Windows: a count too large for the non-backtracking engine still matches as fd does.
    [TestMethod]
    [DataRow("a{99999}", "a", false)]
    [DataRow("a{2}{3}", "aaaaaa", true)]
    public void IsMatch_RegexCrateSyntax_MatchesAsFdDoes(string pattern, string name, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Sensitive).IsMatch(name));
    }

    // Measured with the pinned fd 10.5.2 on Windows; the translator's refusals are pinned in Snip.RustRegex.UnitTests.
    [TestMethod]
    public void Create_APatternTheRegexCrateRefuses_ThrowsItsReasonAndSpan()
    {
        RegexSyntaxException exception = Assert.ThrowsExactly<RegexSyntaxException>(() => NamePattern.Create("\\e", PatternSyntax.Regex, CaseMode.Smart));

        Assert.AreEqual("unrecognized escape sequence", exception.Reason);
        Assert.AreEqual(new Range(0, 2), exception.Spans[0]);
    }

    [TestMethod]
    [DataRow('(', ')')]
    [DataRow('[', ']')]
    public void Create_PartsInOneAnother_AreRefusedPast250(char open, char close)
    {
        Assert.IsTrue(NamePattern.Create(Nested(250), PatternSyntax.Regex, CaseMode.Smart).IsMatch("abc"));

        RegexSyntaxException exception = Assert.ThrowsExactly<RegexSyntaxException>(() => NamePattern.Create(Nested(251), PatternSyntax.Regex, CaseMode.Smart));
        Assert.AreEqual("exceed the maximum number of nested parentheses/brackets (250)", exception.Reason);
        Assert.AreEqual(250..253, exception.Spans[0]);

        Assert.ThrowsExactly<RegexSyntaxException>(() => NamePattern.Create(Nested(100_000), PatternSyntax.Regex, CaseMode.Smart));

        string Nested(int depth) => new string(open, depth) + "a" + new string(close, depth);
    }

    [TestMethod]
    public void Create_FixedStringOfManyBrackets_MatchesItAsItIs()
    {
        string brackets = new('(', 300);

        Assert.IsTrue(NamePattern.Create(brackets, PatternSyntax.FixedString, CaseMode.Smart).IsMatch(brackets));
    }

    [TestMethod]
    [DataRow("(", RegexParseError.InsufficientClosingParentheses, 1)]
    [DataRow("(?P<a>x)(", RegexParseError.InsufficientClosingParentheses, 9)]
    [DataRow("\\x{41})", RegexParseError.InsufficientOpeningParentheses, 7)]
    [DataRow("\\pq", RegexParseError.UnrecognizedUnicodeProperty, 3)]
    [DataRow("[\\p{Foo}]", RegexParseError.UnrecognizedUnicodeProperty, 8)]
    [DataRow("\\p", RegexParseError.InvalidUnicodePropertyEscape, 2)]
    [DataRow("(?i", RegexParseError.InvalidGroupingConstruct, 3)]
    [DataRow("(?<", RegexParseError.InvalidGroupingConstruct, 3)]
    public void Create_ATranslationDotNetRefuses_ThrowsItsErrorAtThePatternOffset(string pattern, RegexParseError error, int offset)
    {
        RegexEngineException exception = Assert.ThrowsExactly<RegexEngineException>(() => NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart));

        Assert.AreEqual(error, exception.ParseError);
        Assert.AreEqual(offset, exception.PatternOffset);
        Assert.IsInstanceOfType<RegexParseException>(exception.InnerException);
    }

    [TestMethod]
    [DataRow("[a&&b]")]
    [DataRow("[a--b]")]
    [DataRow("[a~~b]")]
    [DataRow("[a[^b[^c]]]")]
    [DataRow("[^[^a][^b]]")]
    public void Create_AClassSetOperationNotYetTranslated_ThrowsFormatException(string pattern)
    {
        FormatException exception = Assert.ThrowsExactly<FormatException>(() => NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart));

        Assert.IsInstanceOfType<NotSupportedException>(exception.InnerException);
    }

    [TestMethod]
    [DataRow("abc", false)]
    [DataRow("aBc", true)]
    [DataRow("\\D\\W", false)]
    [DataRow("\\p{Lu}x", false)]
    [DataRow("\\p{Lu", false)]
    [DataRow("\\P{Lu}X", true)]
    [DataRow("\\p", false)]
    [DataRow("(?<Name>x)", false)]
    [DataRow("(?P<Name>x)Y", true)]
    [DataRow("(?<Name", false)]
    [DataRow("(?:A)", true)]
    [DataRow("(?U:a)", false)]
    [DataRow("(?iUR)a(?-U", false)]
    [DataRow("(?U)A", true)]
    [DataRow("\\x{41}", true)]
    [DataRow("\\x41b", true)]
    [DataRow("\\xAB", false)]
    [DataRow("\\u00e9\\U0001D400", true)]
    [DataRow("\\x{zz}a", false)]
    [DataRow("\\x", false)]
    [DataRow("\\", false)]
    public void HasUppercaseLiteral_CountsOnlyLiteralUppercaseLetters(string pattern, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.HasUppercaseLiteral(pattern));
    }
}
