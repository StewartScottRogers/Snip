using System.Text;
using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>What <c>-v</c> reports around <c>-m</c>'s limit and the match <c>--stop-on-nonmatch</c> passes over, at the ends of ripgrep's buffer.</summary>
[TestClass]
public sealed class InvertedLimitTests
{
    [TestMethod]
    public void Search_PastTheLimitWithAMatchAhead_ReportsTheLinesBeforeTheMatch() =>
        Assert.AreEqual("1:aaaa|2-b|3-hit", Search("aaaa\nb\nhit\nc\n", new SearcherOptions { MaxCount = 1, BeforeContext = 2 }));

    [TestMethod]
    public void Search_PastTheLimitWithTheMatchEndingTheInput_ReportsNothingBeforeIt() =>
        Assert.AreEqual("1:aaaa", Search("aaaa\nb\nhit\n", new SearcherOptions { MaxCount = 1, BeforeContext = 2 }));

    [TestMethod]
    public void Search_PastTheLimitWithNoMatchInTheBuffer_Stops() =>
        Assert.AreEqual("1:a", Search("a\nb\nc\nd\nhit\ne\n", new SearcherOptions { MaxCount = 1, BeforeContext = 1, BufferCapacity = 6 }));

    [TestMethod]
    public void Search_StopOnNonmatch_PassesOverTheMatchThatFollowsInTheBuffer() =>
        Assert.AreEqual("1:aaaa|3:b", Search("aaaa\nhit\nb\nhit\nc\n", new SearcherOptions { StopOnNonmatch = true }));

    [TestMethod]
    public void Search_StopOnNonmatchPastTheLimitWithNoMatchInTheBuffer_ReportsTheLinesAfterTheLimit() =>
        Assert.AreEqual("1:aaaa|2:b|3:c", Search("aaaa\nb\nc\n", new SearcherOptions { StopOnNonmatch = true, MaxCount = 1, AfterContext = 2 }));

    [TestMethod]
    public void Search_StopOnNonmatchPastTheLimitInAMappedFile_ReportsTheLinesAfterTheLimit() =>
        Assert.AreEqual(
            "1:a|2:b",
            Search("a\nb\nc\n", new SearcherOptions { StopOnNonmatch = true, MaxCount = 1, AfterContext = 1, DetectBinaryInFirstBufferOnly = true }));

    [TestMethod]
    public void Search_StopOnNonmatchWithTheBlockEndingTheBuffer_StopsAtTheNextMatch() =>
        Assert.AreEqual("1:a|2:b", Search("a\nb\nhit\nc\n", new SearcherOptions { StopOnNonmatch = true, BufferCapacity = 4 }));

    private static string Search(string text, SearcherOptions options)
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["hit"], InvertMatch = true });
        using MemoryStream input = new(Encoding.UTF8.GetBytes(text));
        return string.Join('|', new LineSearcher(matcher, options).Search(input).Select(found => found.Kind switch
        {
            SearchEventKind.Match => $"{found.LineNumber}:{Encoding.UTF8.GetString(found.Line.Span).TrimEnd('\n')}",
            SearchEventKind.Context => $"{found.LineNumber}-{Encoding.UTF8.GetString(found.Line.Span).TrimEnd('\n')}",
            _ => "--",
        }));
    }
}
