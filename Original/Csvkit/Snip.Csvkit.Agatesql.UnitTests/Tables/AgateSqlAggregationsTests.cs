using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agatesql.Tables;

/// <summary>Pins agate 1.14.2's <c>HasNulls</c>, <c>MaxLength</c> and <c>MaxPrecision</c> (<c>agate/aggregations/</c>, <c>agate/utils.py</c> lines 119-151).</summary>
[TestClass]
public sealed class AgateSqlAggregationsTests
{
    /// <summary><c>None in column.values()</c>.</summary>
    [TestMethod]
    public void HasNulls_ColumnWithAndWithoutNone_TellsThemApart()
    {
        AgateTable table = AgateTables.Create(["a", "b"], [new AgateText(), new AgateText()], ["x", null], ["y", "z"]);

        Assert.IsFalse(AgateSqlAggregations.HasNulls(table, 0));
        Assert.IsTrue(AgateSqlAggregations.HasNulls(table, 1));
    }

    /// <summary>The longest value in code points (an astral character is one), None skipped, 0 for no values.</summary>
    [TestMethod]
    public void MaxLength_Values_CountsCodePoints()
    {
        AgateTable table = AgateTables.Create(["a", "b"], [new AgateText(), new AgateText()], ["\U0001F44D\U0001F44D", null], ["abc\uD800", null]);

        Assert.AreEqual(new BigInteger(4), AgateSqlAggregations.MaxLength(table, 0));
        Assert.AreEqual(BigInteger.Zero, AgateSqlAggregations.MaxLength(table, 1));
    }

    /// <summary>
    /// The most decimal places after <c>normalize()</c>: trailing zeroes do not count (<c>1.500</c> has one), zero has
    /// none, a positive exponent adds whole places, NaN and infinity are skipped; past 28 digits in all the places go negative.
    /// </summary>
    [TestMethod]
    [DataRow(new[] { "1.500", "2" }, 1)]
    [DataRow(new[] { "0.000", "12" }, 0)]
    [DataRow(new[] { "1.123", "2", "NaN", "-Infinity" }, 3)]
    [DataRow(new[] { "1E+5", "7.25" }, 2)]
    [DataRow(new[] { "1E+999998" }, -999971)]
    public void MaxPrecision_Values_CountsNormalizedDecimalPlaces(string[] values, int expected)
    {
        AgateTable table = AgateTables.Create(["n"], [new AgateNumber()], [.. values.Select(value => new object?[] { AgateTables.Number(value) })]);

        Assert.AreEqual(new BigInteger(expected), AgateSqlAggregations.MaxPrecision(table, 0));
    }

    /// <summary>None is skipped; with no values the answer is 0.</summary>
    [TestMethod]
    public void MaxPrecision_OnlyNone_IsZero()
    {
        AgateTable table = AgateTables.Create(["n"], [new AgateNumber()], new object?[] { null });

        Assert.AreEqual(BigInteger.Zero, AgateSqlAggregations.MaxPrecision(table, 0));
    }

    /// <summary>Normalizing stops at <c>Emax</c> (999999): <c>100E+999998</c> strips one of two trailing zeroes, leaving 1,000,001 whole places and so -999,973 decimal places.</summary>
    [TestMethod]
    public void MaxPrecision_ExponentAtEmax_StopsStrippingZeroes()
    {
        AgateTable table = AgateTables.Create(["n"], [new AgateNumber()], [AgateTables.Number("100E+999998")]);

        Assert.AreEqual(new BigInteger(-999973), AgateSqlAggregations.MaxPrecision(table, 0));
    }

    /// <summary>Whole and decimal places past the context's 28 digits cut the decimal places to <c>28 - whole</c> (lines 146-149).</summary>
    [TestMethod]
    public void MaxPrecision_PastContextPrecision_CutsDecimalPlaces()
    {
        AgateTable table = AgateTables.Create(["n"], [new AgateNumber()], [AgateTables.Number("12345678901234567890")], [AgateTables.Number("0.0000000001")]);

        Assert.AreEqual(new BigInteger(8), AgateSqlAggregations.MaxPrecision(table, 0));
    }

    /// <summary><c>math.isnan</c> of a signalling NaN raises <c>ValueError</c>.</summary>
    [TestMethod]
    public void MaxPrecision_SignalingNaN_ThrowsValueError()
    {
        AgateTable table = AgateTables.Create(["n"], [new AgateNumber()], [AgateTables.Number("sNaN")]);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateSqlAggregations.MaxPrecision(table, 0));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("cannot convert signaling NaN to float", error.Message);
    }
}
