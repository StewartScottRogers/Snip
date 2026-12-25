namespace Snip.Fd.Filters.UnitTests;

/// <summary>The rule was read in fd 10.5.2's source, for fd applies it on Linux and macOS only.</summary>
[TestClass]
public sealed class LeadingDotPatternTests
{
    [TestMethod]
    [DataRow("^\\.git", PatternSyntax.Regex, true)]
    [DataRow("^\\.", PatternSyntax.Regex, true)]
    [DataRow("\\A\\.git", PatternSyntax.Regex, true)]
    [DataRow("(?m)^\\.git", PatternSyntax.Regex, false)]
    [DataRow("\\b\\.git", PatternSyntax.Regex, false)]
    [DataRow("^git", PatternSyntax.Regex, false)]
    [DataRow("^.git", PatternSyntax.Regex, false)]
    [DataRow("\\.git", PatternSyntax.Regex, false)]
    [DataRow("^", PatternSyntax.Regex, false)]
    [DataRow("(\\.)a", PatternSyntax.Regex, false)]
    [DataRow("^(\\.)", PatternSyntax.Regex, false)]
    [DataRow("^\\.(", PatternSyntax.Regex, false)]
    [DataRow("", PatternSyntax.Regex, false)]
    [DataRow(".git*", PatternSyntax.Glob, true)]
    [DataRow("*.git", PatternSyntax.Glob, false)]
    [DataRow(".git", PatternSyntax.Exact, true)]
    [DataRow("git", PatternSyntax.Exact, false)]
    [DataRow(".git", PatternSyntax.FixedString, false)]
    public void IsOne_TellsWhetherOnlyNamesWithALeadingDotMatch(string pattern, PatternSyntax syntax, bool expected)
    {
        Assert.AreEqual(expected, LeadingDotPattern.IsOne(pattern, syntax));
    }
}
