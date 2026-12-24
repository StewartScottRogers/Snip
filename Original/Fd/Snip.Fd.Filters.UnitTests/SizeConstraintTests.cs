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
    [DataRow("-0b", SizeComparison.AtMost, 0UL)]
    [DataRow("000000000000000000000000001k", SizeComparison.Exactly, 1_000UL)]
    [DataRow("1\u212A", SizeComparison.Exactly, 1_000UL)]
    [DataRow("18446744073709551615b", SizeComparison.Exactly, ulong.MaxValue)]
    [DataRow("18446744073709551k", SizeComparison.Exactly, 18_446_744_073_709_551_000UL)]
    [DataRow("16777215ti", SizeComparison.Exactly, 18_446_742_974_197_923_840UL)]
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
    [DataRow("18446744073709551616b")]
    [DataRow("18446744073709552k")]
    [DataRow("16777216ti")]
    [DataRow("")]
    [DataRow("+")]
    [DataRow("+-1k")]
    [DataRow(" 1k")]
    [DataRow("1k\n")]
    [DataRow("1 k")]
    [DataRow("1bb")]
    [DataRow("1ib")]
    [DataRow("1kbi")]
    [DataRow("\uFF11k")]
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
    public void IsSatisfiedBy_EntryWithoutALength_Fails()
    {
        Assert.IsFalse(new SizeConstraint(SizeComparison.AtMost, ulong.MaxValue).IsSatisfiedBy(FilterEntries.Directory("d", empty: true)));
    }
}
