namespace Snip.Miller.Records;

[TestClass]
public sealed class MillerJoinedTextTests
{
    private const long LongestText = 0x3FFFFFDF;

    [TestMethod]
    [DataRow(new long[0], 0L)]
    [DataRow(new long[] { 0 }, 0L)]
    [DataRow(new long[] { 3 }, 3L)]
    [DataRow(new long[] { 3, 0, 4 }, 11L)]
    public void LengthOf_Parts_CountsTheSeparatorsBetweenThem(long[] parts, long expected) =>
        Assert.AreEqual(expected, MillerJoinedText.LengthOf(parts, 2));

    [TestMethod]
    public void ThrowIfTooLong_TheLongestText_Passes() => MillerJoinedText.ThrowIfTooLong(LongestText);

    /// <summary>Each of two arrays nested 17,000 deep has a text a string holds, and both together do not.</summary>
    [TestMethod]
    public void ThrowIfTooLong_TwoValuesThatEachFit_Throws()
    {
        long one = MillerValueString.LengthOf(NestedArrays(17_000));

        MillerTextTooLongException exception = Assert.ThrowsExactly<MillerTextTooLongException>(
            () => MillerJoinedText.ThrowIfTooLong(MillerJoinedText.LengthOf([one, one], 1)));

        Assert.IsLessThan(LongestText, one);
        Assert.AreEqual($"mlr: a text joined from several values would be {(2 * one) + 1} characters, which is too long.", exception.Message);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(200)]
    public void LengthOf_Value_IsTheLengthOfItsText(int levels)
    {
        MillerValue value = NestedArrays(levels);

        Assert.AreEqual(MillerValueString.Of(value).Length, MillerValueString.LengthOf(value));
    }

    [TestMethod]
    public void LengthOf_Scalar_CountsUtf16Characters()
    {
        Assert.AreEqual(3L, MillerValueString.LengthOf(MillerValue.FromString("a\U0001F600")));
        Assert.AreEqual(8L, MillerValueString.LengthOf(MillerValue.Absent));
    }

    [TestMethod]
    public void ThrowIfTooLong_ShortValue_Passes() => MillerValueString.ThrowIfTooLong(NestedArrays(200));

    [TestMethod]
    public void ThrowIfTooLong_DeepValue_Throws()
    {
        MillerTextTooLongException exception = Assert.ThrowsExactly<MillerTextTooLongException>(() => MillerValueString.ThrowIfTooLong(NestedArrays(100_000)));

        Assert.AreEqual("mlr: a deeply nested value's JSON text would be 20000000000 characters, which is too long.", exception.Message);
    }

    private static MillerValue NestedArrays(int levels)
    {
        MillerValue nested = MillerValue.FromArray([]);
        for (int level = 1; level < levels; level++)
        {
            nested = MillerValue.FromArray([nested]);
        }

        return nested;
    }
}
