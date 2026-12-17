using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Pins GitByteReader's varints.</summary>
[TestClass]
public sealed class GitByteReaderTests
{
    [TestMethod]
    [DataRow(0L)]
    [DataRow(127L)]
    [DataRow(128L)]
    [DataRow(1_000_000L)]
    public void ReadOffsetVarint_EncodedValue_RoundTrips(long value)
    {
        Assert.AreEqual(value, new GitByteReader(GitFixture.OffsetVarint(value), 0).ReadOffsetVarint());
    }

    [TestMethod]
    [DataRow(0L)]
    [DataRow(300L)]
    [DataRow(5_000_000_000L)]
    public void ReadSizeVarint_EncodedValue_RoundTrips(long value)
    {
        Assert.AreEqual(value, new GitByteReader(GitFixture.SizeVarint(value), 0).ReadSizeVarint());
    }
}
