namespace Snip.Fd.Filters.UnitTests;

[TestClass]
public sealed class SizeConstraintTests
{
    [TestMethod]
    [DataRow("+1k", SizeComparison.AtLeast, 1_000UL)]
    [DataRow("-1k", SizeComparison.AtMost, 1_000UL)]
    [DataRow("1000b", SizeComparison.Exactly, 1_000UL)]
    [DataRow("+1K", SizeComparison.AtLeast, 1_000UL)]
    [DataRow("+1kb", SizeComparison.AtLeast, 1_000UL)]
    [DataRow("+1ki", SizeComparison.AtLeast, 1_024UL)]
    [DataRow("+1KiB", SizeComparison.AtLeast, 1_024UL)]
    [DataRow("1m", SizeComparison.Exactly, 1_000_000UL)]
    [DataRow("1mi", SizeComparison.Exactly, 1_048_576UL)]
    [DataRow("1g", SizeComparison.Exactly, 1_000_000_000UL)]
    [DataRow("1gib", SizeComparison.Exactly, 1_073_741_824UL)]
    [DataRow("-1t", SizeComparison.AtMost, 1_000_000_000_000UL)]
    [DataRow("-1tib", SizeComparison.AtMost, 1_099_511_627_776UL)]
    [DataRow("+0b", SizeComparison.AtLeast, 0UL)]
    public void TryParse_ValidConstraint_GivesComparisonAndBytes(string text, SizeComparison comparison, ulong bytes)
    {
        Assert.IsTrue(SizeConstraint.TryParse(text, out SizeConstraint? constraint));
        Assert.AreEqual(new SizeConstraint(comparison, bytes), constraint);
    }

    [TestMethod]
    [DataRow("1x")]
    [DataRow("+1.5k")]
    [DataRow("2000")]
    [DataRow("k")]
    [DataRow("99999999999999999999b")]
    [DataRow("20000000tib")]
    public void TryParse_InvalidConstraint_Fails(string text)
    {
        Assert.IsFalse(SizeConstraint.TryParse(text, out SizeConstraint? constraint));
        Assert.IsNull(constraint);
    }

    [TestMethod]
    [DataRow(SizeComparison.AtLeast, 999L, false)]
    [DataRow(SizeComparison.AtLeast, 1000L, true)]
    [DataRow(SizeComparison.AtMost, 1000L, true)]
    [DataRow(SizeComparison.AtMost, 1001L, false)]
    [DataRow(SizeComparison.Exactly, 1000L, true)]
    [DataRow(SizeComparison.Exactly, 2000L, false)]
    public void IsSatisfiedBy_File_ComparesLength(SizeComparison comparison, long length, bool expected)
    {
        Assert.AreEqual(expected, new SizeConstraint(comparison, 1000).IsSatisfiedBy(FilterEntries.File("k.bin", length)));
    }

    [TestMethod]
    public void IsSatisfiedBy_Directory_Fails()
    {
        Assert.IsFalse(new SizeConstraint(SizeComparison.AtMost, 1_000_000).IsSatisfiedBy(FilterEntries.Directory("d", empty: true)));
    }
}
