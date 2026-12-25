using System.Text.RegularExpressions;
using Snip.Jq.Builtins.Strings.Oniguruma;
using Snip.Jq.Evaluator.Engine;

namespace Snip.Jq.Builtins.Strings.UnitTests.Oniguruma;

/// <summary>Matches outside the text, which .NET gives where it loses count of its captures (ADR-0449).</summary>
[TestClass]
public sealed class JqMatchBoundsTests
{
    [TestMethod]
    public void Check_MatchInTheText_IsGivenBack()
    {
        Match match = Regex.Match("aab", "(a)b|(c)");

        Assert.AreSame(match, JqMatchBounds.Check(match, 1, 3));
    }

    [TestMethod]
    public void Check_NoMatch_IsGivenBack() => Assert.AreSame(Match.Empty, JqMatchBounds.Check(Match.Empty, 5, 0));

    [TestMethod]
    [DataRow(2, 3)]
    [DataRow(1, 2)]
    public void Check_MatchBeforeTheStartOrPastTheEnd_IsAnError(int start, int length)
    {
        JqError error = Assert.ThrowsExactly<JqError>(() => JqMatchBounds.Check(Regex.Match("aab", "ab"), start, length));

        Assert.AreEqual("Regex failure: snip cannot match this pattern: .NET's regular expressions failed on the text", error.Message);
    }

    [TestMethod]
    [DataRow(0, 0, 0, true)]
    [DataRow(1, 2, 3, true)]
    [DataRow(1, 3, 3, false)]
    [DataRow(-1, 1, 3, false)]
    [DataRow(2, -1, 3, false)]
    public void IsWithin_Piece_TellsWhetherItLiesInTheText(int index, int pieceLength, int length, bool expected) =>
        Assert.AreEqual(expected, JqMatchBounds.IsWithin(index, pieceLength, length));
}
