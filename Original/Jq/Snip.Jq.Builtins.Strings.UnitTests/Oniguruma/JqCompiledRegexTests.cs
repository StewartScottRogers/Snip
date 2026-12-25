using System.Text.RegularExpressions;
using Snip.Jq.Builtins.Strings.Oniguruma;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings.UnitTests.Oniguruma;

/// <summary>The cache of compiled patterns.</summary>
[TestClass]
public sealed class JqCompiledRegexTests
{
    [TestMethod]
    public void For_SamePatternTwice_GivesTheCompiledPatternAgain()
    {
        JqRegexModifiers modifiers = JqRegexModifiers.Parse(JqValue.Null);

        JqCompiledRegex first = JqCompiledRegex.For("cache-same-[a-z]+", modifiers, Regex.InfiniteMatchTimeout);
        JqCompiledRegex second = JqCompiledRegex.For("cache-same-[a-z]+", modifiers, Regex.InfiniteMatchTimeout);

        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void For_MorePatternsThanTheCacheHolds_StillCompilesEach()
    {
        JqRegexModifiers modifiers = JqRegexModifiers.Parse(new JqString("i"));

        JqCompiledRegex[] compiled = [.. Enumerable.Range(0, 300).Select(number => JqCompiledRegex.For($"cache-many-{number}", modifiers, Regex.InfiniteMatchTimeout))];

        Assert.IsTrue(compiled[299].Search.IsMatch("CACHE-MANY-299"));
    }

    [TestMethod]
    public void WithLimit_RepetitionBeforeAWordBoundary_KeepsWhatItMatchesAndTheLimit()
    {
        JqCompiledRegex compiled = JqCompiledRegex.For("[^a-z]+\\b-", JqRegexModifiers.Parse(JqValue.Null), TimeSpan.FromMinutes(1)).WithLimit(TimeSpan.FromMinutes(2));

        Regex[] forms = [compiled.Search, compiled.Anchored, compiled.AnchoredNotEmpty, compiled.EndingBefore(1)];

        foreach (Regex form in forms)
        {
            Assert.AreEqual(" 12-", form.Match("aa 12-x", 2).Value);
            Assert.AreEqual(TimeSpan.FromMinutes(2), form.MatchTimeout);
        }
    }

    /// <summary>A pattern written another way gives characters back, which can take for ever, and must still stop.</summary>
    [TestMethod]
    [Timeout(120_000)]
    public void Search_HostileRepetitionBeforeAWordBoundary_StopsAtItsLimit()
    {
        JqCompiledRegex compiled = JqCompiledRegex.For("(?:([^a-z]+)1?)+\\b=", JqRegexModifiers.Parse(JqValue.Null), TimeSpan.FromMilliseconds(50));

        Assert.ThrowsExactly<RegexMatchTimeoutException>(() => compiled.Search.IsMatch(string.Concat(Enumerable.Repeat("1-", 40))));
    }
}
