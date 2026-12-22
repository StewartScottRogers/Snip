namespace Snip.Miller.Formats.Abstractions;

[TestClass]
public sealed class GoRegexPieceTests
{
    [TestMethod]
    [DataRow(0, 0, 0, 2, 1)]
    [DataRow(0, null, 0, 2, 3)]
    [DataRow(3, null, 3, 2, 4)]
    [DataRow(2, 5, 5, 2, 8)]
    public void Repeat_Count_GivesCopiesHeightAndSize(int minimum, int? maximum, int copies, int height, int size)
    {
        GoRegexPiece repeated = GoRegexPiece.Single.Repeat(minimum, maximum);

        Assert.AreEqual(new GoRegexPiece(copies, height, size), repeated);
    }

    [TestMethod]
    public void Alternation_OfTwo_AddsOneInstruction()
    {
        GoRegexPiece group = GoRegexPiece.Single.Capture();

        Assert.AreEqual(new GoRegexPiece(0, 3, 5), GoRegexPiece.Alternation([group, GoRegexPiece.Single]));
    }
}
