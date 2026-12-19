using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Table;

/// <summary>Python's <c>==</c> and <c>hash</c> for the values agate casts, as a <c>dict</c> lookup in <c>Table.join</c> uses them.</summary>
[TestClass]
public sealed class PythonEqualityKeyTests
{
    [TestMethod]
    [DataRow("1", "1.0", DisplayName = "Decimal('1') == Decimal('1.0')")]
    [DataRow("100", "1E+2", DisplayName = "Decimal('100') == Decimal('1E+2')")]
    [DataRow("0", "-0.00", DisplayName = "Decimal('0') == Decimal('-0.00')")]
    [DataRow("Infinity", "inf", DisplayName = "Decimal('Infinity') == Decimal('inf')")]
    public void For_EqualDecimals_GivesEqualKeys(string left, string right)
    {
        object leftKey = PythonEqualityKey.For(PythonDecimal.Parse(left));
        object rightKey = PythonEqualityKey.For(PythonDecimal.Parse(right));

        Assert.AreEqual(leftKey, rightKey);
        Assert.AreEqual(leftKey.GetHashCode(), rightKey.GetHashCode());
    }

    [TestMethod]
    [DataRow("1", "-1", DisplayName = "1 != -1")]
    [DataRow("1", "10", DisplayName = "1 != 10")]
    [DataRow("Infinity", "-Infinity", DisplayName = "Infinity != -Infinity")]
    [DataRow("NaN", "NaN", DisplayName = "NaN != NaN (hashed by identity)")]
    public void For_UnequalDecimals_GivesUnequalKeys(string left, string right)
    {
        object leftKey = PythonEqualityKey.For(PythonDecimal.Parse(left));
        object rightKey = PythonEqualityKey.For(PythonDecimal.Parse(right));

        Assert.AreNotEqual(leftKey, rightKey);
    }

    [TestMethod]
    public void For_Booleans_EqualTheirNumbers()
    {
        Assert.AreEqual(PythonEqualityKey.For(PythonDecimal.Parse("1.0")), PythonEqualityKey.For(true));
        Assert.AreEqual(PythonEqualityKey.For(PythonDecimal.Parse("0")), PythonEqualityKey.For(false));
        Assert.AreNotEqual(PythonEqualityKey.For(true), PythonEqualityKey.For(false));
    }

    [TestMethod]
    public void For_None_EqualsNoneOnly()
    {
        Assert.AreEqual(PythonEqualityKey.For(null), PythonEqualityKey.For(null));
        Assert.AreNotEqual(PythonEqualityKey.For(null), PythonEqualityKey.For(string.Empty));
    }

    [TestMethod]
    public void For_Strings_CompareOrdinally()
    {
        Assert.AreEqual(PythonEqualityKey.For("a"), PythonEqualityKey.For("a"));
        Assert.AreNotEqual(PythonEqualityKey.For("a"), PythonEqualityKey.For("A"));
        Assert.AreNotEqual(PythonEqualityKey.For("1"), PythonEqualityKey.For(PythonDecimal.Parse("1")));
    }

    [TestMethod]
    public void For_AwareDateTimes_CompareInUtc()
    {
        PythonDateTime utc = new(new DateTime(2020, 1, 2, 3, 0, 0), TimeSpan.Zero);
        PythonDateTime plusOne = new(new DateTime(2020, 1, 2, 4, 0, 0), TimeSpan.FromHours(1));
        PythonDateTime naive = new(new DateTime(2020, 1, 2, 3, 0, 0), null);

        Assert.AreEqual(PythonEqualityKey.For(utc), PythonEqualityKey.For(plusOne));
        Assert.AreNotEqual(PythonEqualityKey.For(utc), PythonEqualityKey.For(naive));
        Assert.AreEqual(PythonEqualityKey.For(naive), PythonEqualityKey.For(new PythonDateTime(new DateTime(2020, 1, 2, 3, 0, 0), null)));
    }

    [TestMethod]
    public void For_DateAndMidnightDateTime_AreUnequal()
    {
        PythonDate date = new(new DateOnly(2020, 1, 2));
        PythonDateTime midnight = new(new DateTime(2020, 1, 2), null);

        Assert.AreNotEqual(PythonEqualityKey.For(date), PythonEqualityKey.For(midnight));
        Assert.AreEqual(PythonEqualityKey.For(date), PythonEqualityKey.For(new PythonDate(new DateOnly(2020, 1, 2))));
    }

    [TestMethod]
    public void For_TimeDeltas_CompareByDuration()
    {
        Assert.AreEqual(PythonEqualityKey.For(new PythonTimeDelta(0, 86400, 0)), PythonEqualityKey.For(new PythonTimeDelta(1, 0, 0)));
    }
}
