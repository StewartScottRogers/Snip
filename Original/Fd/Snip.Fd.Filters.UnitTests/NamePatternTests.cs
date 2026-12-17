using Snip.Globset;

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

    [TestMethod]
    [DataRow("(")]
    [DataRow("(?=a)")]
    public void Create_InvalidOrUnsupportedRegex_ThrowsFormatException(string pattern)
    {
        FormatException exception = Assert.ThrowsExactly<FormatException>(() => NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart));

        Assert.IsNotNull(exception.InnerException);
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
    [DataRow("\\", false)]
    public void HasUppercaseLiteral_CountsOnlyLiteralUppercaseLetters(string pattern, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.HasUppercaseLiteral(pattern));
    }
}
