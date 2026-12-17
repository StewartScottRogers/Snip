using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Pins GitDelta's copy and insert instructions and its checks.</summary>
[TestClass]
public sealed class GitDeltaTests
{
    [TestMethod]
    public void Apply_CopyWithEveryOffsetAndSizeByte_CopiesTheRange()
    {
        byte[] source = [.. Enumerable.Range(0, 300).Select(value => (byte)value)];
        byte[] delta = [.. GitFixture.SizeVarint(300), .. GitFixture.SizeVarint(2), 0xFF, 0x2C, 0, 0, 0, 2, 0, 0];

        CollectionAssert.AreEqual(new byte[] { 44, 45 }, GitDelta.Apply(source, delta));
    }

    [TestMethod]
    public void Apply_CopyOfSizeZero_CopiesSixtyFourKibibytes()
    {
        byte[] source = new byte[0x10000];
        source[^1] = 7;
        byte[] delta = [.. GitFixture.SizeVarint(0x10000), .. GitFixture.SizeVarint(0x10000), 0x80];

        Assert.AreEqual(7, GitDelta.Apply(source, delta)[^1]);
    }

    [TestMethod]
    [DataRow(new byte[] { 3, 1, 0x7F })]
    [DataRow(new byte[] { 2, 1, 0 })]
    [DataRow(new byte[] { 2, 3, 1, 65 })]
    [DataRow(new byte[] { 2, 3, 0x91, 1, 2 })]
    public void Apply_InvalidDelta_Throws(byte[] delta)
    {
        Assert.ThrowsExactly<InvalidDataException>(() => GitDelta.Apply([1, 2], delta));
    }
}
