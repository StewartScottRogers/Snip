using Snip.Jq.Builtins.Strings.Oniguruma;

namespace Snip.Jq.Builtins.Strings.UnitTests.Oniguruma;

/// <summary>
/// Lazy repetitions of what can match no text, in which .NET 10's engine loses count unless they are written another way (ADR-0449).
/// Every answer was measured with the pinned jq-1.8.2.
/// </summary>
[TestClass]
public sealed class JqLazyRepetitionTests
{
    [TestMethod]
    [DataRow("ab---cd", "(?>(?:-*)+?-)x", "[]")]
    [DataRow("aab--bc", "(?:(?:a?)+?b|c)", "[[0,3,\"aab\",[]],[5,1,\"b\",[]],[6,1,\"c\",[]]]")]
    [DataRow("aabb", "(-{0,2}?)+?[ab]??|-{0,2}x?[^a]*", "[[0,0,\"\",[null]],[1,0,\"\",[null]],[2,0,\"\",[null]],[3,0,\"\",[null]],[4,0,\"\",[null]]]")]
    [DataRow("bca--", "(?:.+)+?(a?|)*?-\\1", "[[0,5,\"bca--\",[null]]]")]
    [DataRow("abcabc", "c(?:a?)+?(?=a{0,2}[ab]|(?:b{0,2}?a+?)??)|a", "[[0,1,\"a\",[]],[2,2,\"ca\",[]],[5,1,\"c\",[]]]")]
    [DataRow("-a-b", "(|(|-)*?)+?a+b|c+b??b", "[]")]
    [DataRow("-a-b", "a|((b?)+?\\b)", "[[1,1,\"a\",[null,null]],[2,0,\"\",[null,null]],[3,1,\"b\",[null,null]],[4,0,\"\",[null,null]]]")]
    [DataRow("", "(?:(?:(?:(?:(-+c?)+?)?)+?)+?)*|b", "[[0,0,\"\",[null]]]")]
    [DataRow("aab", "(a)(?:\\1?)+?b", "[[0,3,\"aab\",[null]]]")]
    [DataRow("aab", "(?<n>a)(?:\\k<n>|x)*?b", "[[0,3,\"aab\",[\"n\"]]]")]
    [DataRow("aab", "(a)?(?:(?(1)a|c)){2,}?b", "[]")]
    [DataRow("xab", "(?<n>x)(?:(?(<n>)a|c)|b){1,3}?$", "[[0,3,\"xab\",[\"n\"]]]")]
    [DataRow("xaab", "x(?:a?)??(?:a*){2}?b", "[[0,4,\"xaab\",[]]]")]
    public void Matches_LazyRepetitionOfWhatMayBeEmpty_MatchesJq(string text, string pattern, string expected)
    {
        Assert.AreEqual(expected, PatternRunner.Matches(text, pattern));
    }

    [TestMethod]
    [DataRow("(?:a?)+?", "(?:(?:a?)(?=[\\s\\S]|\\z)){1,2147483646}?")]
    [DataRow("(?:a|)*?", "(?:(?:a|)(?=[\\s\\S]|\\z)){0,2147483646}?")]
    [DataRow("(?:|a){2,}?", "(?:(?:|a)(?=[\\s\\S]|\\z)){2,2147483646}?")]
    [DataRow("(?:a{0,2}b*){1,3}?", "(?:(?:a{0,2}b*)(?=[\\s\\S]|\\z)){1,3}?")]
    [DataRow("(?:(?!a)b?)+?", "(?:(?:(?!a)b?)(?=[\\s\\S]|\\z)){1,2147483646}?")]
    [DataRow("(?:(?i)\\b(?>a??))??", "(?:(?:(?i)\\b(?>a??))(?=[\\s\\S]|\\z))??")]
    public void Translate_LazyRepetitionOfWhatMayBeEmpty_IsWrittenAnotherWay(string pattern, string expected)
    {
        Assert.AreEqual(expected, JqOnigurumaPattern.Translate(pattern, false).Pattern);
    }

    /// <summary>What .NET matches rightly stays as it is, and as fast.</summary>
    [TestMethod]
    [DataRow("(?:ab)+?")]
    [DataRow("(?:a?b|c)*?")]
    [DataRow("(?:a*(?:b|cd?)){2,}?")]
    [DataRow("(?:a?)+")]
    [DataRow("a*?b+?c??")]
    public void Translate_OtherRepetition_StaysAsItIs(string pattern)
    {
        Assert.AreEqual(pattern, JqOnigurumaPattern.Translate(pattern, false).Pattern);
    }
}
