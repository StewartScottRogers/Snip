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

        JqCompiledRegex first = JqCompiledRegex.For("cache-same-[a-z]+", modifiers, System.Text.RegularExpressions.Regex.InfiniteMatchTimeout);
        JqCompiledRegex second = JqCompiledRegex.For("cache-same-[a-z]+", modifiers, System.Text.RegularExpressions.Regex.InfiniteMatchTimeout);

        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void For_MorePatternsThanTheCacheHolds_StillCompilesEach()
    {
        JqRegexModifiers modifiers = JqRegexModifiers.Parse(new JqString("i"));

        JqCompiledRegex[] compiled = [.. Enumerable.Range(0, 300).Select(number => JqCompiledRegex.For($"cache-many-{number}", modifiers, System.Text.RegularExpressions.Regex.InfiniteMatchTimeout))];

        Assert.IsTrue(compiled[299].Search.IsMatch("CACHE-MANY-299"));
    }
}
