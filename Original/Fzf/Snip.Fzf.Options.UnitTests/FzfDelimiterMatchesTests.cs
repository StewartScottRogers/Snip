using System.Text.RegularExpressions;

namespace Snip.Fzf.Options;

[TestClass]
public sealed class FzfDelimiterMatchesTests
{
    [TestMethod]
    [DataRow("b*", "abba", new[] { 0, 1, 4 })]
    [DataRow("b|$", "abb", new[] { 1, 2 })]
    [DataRow("x", "ab", new int[0])]
    public void FindAll_LeavesOutAnEmptyMatchWhereThePreviousOneEnded(string pattern, string text, int[] starts)
    {
        CollectionAssert.AreEqual(starts, FzfDelimiterMatches.FindAll(new Regex(pattern), text).Select(match => match.Index).ToArray());
    }
}
