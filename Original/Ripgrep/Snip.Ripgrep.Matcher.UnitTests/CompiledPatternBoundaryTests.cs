using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>Repetitions before a word boundary, from which .NET's engine that backtracks does not always give back a character (ADR-0441).</summary>
[TestClass]
public sealed class CompiledPatternBoundaryTests
{
    [TestMethod]
    [DataRow("[^a-z]+\\b-", 2, 4)]
    [DataRow("[^a-z]+?\\b-", 2, 4)]
    [DataRow("(?i)[^k]+\\b-", 0, 6)]
    [DataRow("\\D+\\B.", 0, 2)]
    [DataRow(" +\\B|2-", 4, 2)]
    public void FindInContext_RepetitionBeforeABoundary_GivesBackCharacters(string expression, int index, int length)
    {
        CapturedMatch? match = new CompiledPattern(expression, RegexOptions.CultureInvariant, new MatcherOptions()).FindInContext("aa 12-x", 0);

        Assert.IsNotNull(match);
        Assert.AreEqual((index, length), (match.Span.Index, match.Span.Length));
    }
}
