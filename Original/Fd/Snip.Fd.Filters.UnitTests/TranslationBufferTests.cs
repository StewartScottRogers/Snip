namespace Snip.Fd.Filters;

[TestClass]
public sealed class TranslationBufferTests
{
    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(-1, 0)]
    [DataRow(1, 4)]
    [DataRow(2, 5)]
    [DataRow(3, 9)]
    public void PatternOffset_AnOffsetIntoTheExpression_MapsJustPastItsSourceCharacter(int offset, int expected)
    {
        TranslationBuffer buffer = new();
        buffer.AppendSource("abcdef", 3, 2);
        buffer.Append("x", 7);

        Assert.AreEqual(expected, buffer.PatternOffset(offset, 9));
    }
}
