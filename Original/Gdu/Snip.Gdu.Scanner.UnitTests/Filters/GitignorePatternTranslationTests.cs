namespace Snip.Gdu.Scanner.Filters;

[TestClass]
public sealed class GitignorePatternTranslationTests
{
    [TestMethod]
    [DataRow("build", @"(?:.*[\\/])?build")]
    [DataRow("./build/", @"(?:.*[\\/])?build")]
    [DataRow("**/build", @"(?:.*[\\/])?build")]
    [DataRow("build/**", @"(?:.*[\\/])?build")]
    [DataRow("a/**/b", @"(?:.*[\\/])?a(?:[\\/].*)?[\\/]b")]
    [DataRow("a**b", @"(?:.*[\\/])?a.*b")]
    [DataRow("*.log", @"(?:.*[\\/])?[^\\/]*\.log")]
    [DataRow("a/b", @"(?:.*[\\/])?a[\\/]b")]
    [DataRow("a?c", @"(?:.*[\\/])?a[^\\/]c")]
    [DataRow(@"a\*", @"(?:.*[\\/])?a\*")]
    [DataRow(@"a\", @"(?:.*[\\/])?a\\")]
    [DataRow("[!a]x", @"(?:.*[\\/])?[^a]x")]
    [DataRow("[^a]x", @"(?:.*[\\/])?[^a]x")]
    [DataRow("[]a]x", @"(?:.*[\\/])?[]a]x")]
    [DataRow("[[:alpha:]]x", @"(?:.*[\\/])?[[:alpha:]]x")]
    [DataRow("[ab", @"(?:.*[\\/])?\[ab")]
    [DataRow("[[:ab", @"(?:.*[\\/])?\[\[:ab")]
    [DataRow("a+b(c)", @"(?:.*[\\/])?a\+b\(c\)")]
    [DataRow("/top", "top")]
    public void Translate_Pattern_GivesGdusRegularExpression(string pattern, string expected)
    {
        Assert.AreEqual(expected, GitignorePatternTranslation.Translate(pattern, []));
    }

    [TestMethod]
    public void Translate_RootedPattern_IsAnchoredAtEachRoot()
    {
        Assert.AreEqual(@"(?:/r|C:\\t)[\\/]x", GitignorePatternTranslation.Translate("/x", ["/r/", @"C:\t"]));
    }

    [TestMethod]
    [DataRow("/")]
    [DataRow("//")]
    public void Translate_NoName_Throws(string pattern)
    {
        ArgumentException failure = Assert.ThrowsExactly<ArgumentException>(() => GitignorePatternTranslation.Translate(pattern, []));

        Assert.AreEqual("pattern has no name to match", failure.Message);
    }
}
