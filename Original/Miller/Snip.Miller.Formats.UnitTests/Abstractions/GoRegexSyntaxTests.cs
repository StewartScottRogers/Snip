namespace Snip.Miller.Formats.Abstractions;

/// <summary>Patterns mlr 6.24.0 accepts (<c>mlr --idkvp --ifs-regex PATTERN cat</c>); <see cref="GoRegexTests"/> has those it refuses.</summary>
[TestClass]
public sealed class GoRegexSyntaxTests
{
    [TestMethod]
    [DataRow(@"$?")]
    [DataRow(@"()*")]
    [DataRow(@"(?<n>a)")]
    [DataRow(@"(?<n>a)(?<n>b)")]
    [DataRow(@"(?P<n>a)")]
    [DataRow(@"(?i-s)a")]
    [DataRow(@"(a)\12")]
    [DataRow(@"(a{0,}){1000}")]
    [DataRow(@"(a{100}){0}")]
    [DataRow(@"[[:^alpha:]]")]
    [DataRow(@"[[:alpha:]]")]
    [DataRow(@"[[:foo]")]
    [DataRow(@"[[=a=]]")]
    [DataRow(@"[\-a]")]
    [DataRow(@"[\w-z]")]
    [DataRow(@"[]a]")]
    [DataRow(@"[a-]")]
    [DataRow(@"[a-z-9]")]
    [DataRow(@"\12")]
    [DataRow(@"\Q*\E+")]
    [DataRow(@"\Qa")]
    [DataRow(@"\_")]
    [DataRow(@"\b+")]
    [DataRow(@"\pZ")]
    [DataRow(@"\p{Greek}")]
    [DataRow(@"\p{^Greek}")]
    [DataRow(@"\p{greek}")]
    [DataRow(@"\p{uppercase letter}")]
    [DataRow(@"\x{41}")]
    [DataRow(@"^*")]
    [DataRow(@"a(?i)*")]
    [DataRow(@"a*(?i)*")]
    [DataRow(@"a{,2}")]
    [DataRow(@"a{01}")]
    [DataRow(@"a{2,}")]
    [DataRow(@"[\a-\v]")]
    [DataRow(@"a{2")]
    [DataRow(@"{,2}")]
    public void Check_PatternGoAccepts_DoesNotThrow(string pattern) => GoRegexSyntax.Check(pattern);

    [TestMethod]
    [DataRow("(", 999, "a", ")")]
    [DataRow("(?:", 1001, "a", ")")]
    [DataRow("a(", 499, "b", ")")]
    public void Check_DeepPatternWithinGosLimit_DoesNotThrow(string open, int depth, string inside, string close) =>
        GoRegexSyntax.Check(Repeated(open, depth) + inside + Repeated(close, depth));

    [TestMethod]
    [DataRow("(", 3353, "){1000}")]
    [DataRow("(", 3351, "*){1000}")]
    [DataRow("(", 3352, "+){1000}")]
    [DataRow("(()", 3350, "){1000}")]
    public void Check_LargePatternWithinGosLimit_DoesNotThrow(string before, int count, string after) =>
        GoRegexSyntax.Check(before + Repeated(@"\pL", count) + after);

    private static string Repeated(string text, int count) => string.Concat(Enumerable.Repeat(text, count));
}
