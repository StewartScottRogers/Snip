using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// Expected results were measured from mlr 6.24.0's DSL, which shares these disposition matrices,
/// e.g. <c>mlr -n put 'end{print 9223372036854775807 + 1}'</c>.
/// </summary>
[TestClass]
public sealed class MillerArithmeticTests
{
    private const long MinInt = long.MinValue;

    [TestMethod]
    public void Plus_Bytes_IsError()
    {
        MillerValue sum = MillerArithmetic.Plus(MillerValue.FromInt(1), MillerValue.FromBytes([1, 2]));

        Assert.AreEqual(MillerValueKind.Error, sum.Kind);
    }

    [TestMethod]
    public void Max_BytesFirst_IsError()
    {
        MillerValue maximum = MillerArithmetic.Max(MillerValue.FromBytes([1]), MillerValue.FromInt(1));

        Assert.AreEqual(MillerValueKind.Error, maximum.Kind);
    }

    [TestMethod]
    public void Plus_IntOverflow_GivesFloat()
    {
        MillerValue sum = MillerArithmetic.Plus(MillerValue.FromInt(long.MaxValue), MillerValue.FromInt(1));

        Assert.AreEqual("9223372036854776000", sum.OutputText);
    }

    [TestMethod]
    public void Plus_MostNegativeTwice_WrapsToIntZeroAsGo()
    {
        MillerValue sum = MillerArithmetic.Plus(MillerValue.FromInt(MinInt), MillerValue.FromInt(MinInt));

        Assert.AreEqual(MillerValueKind.Int, sum.Kind);
        Assert.AreEqual(0L, sum.IntValue);
    }

    [TestMethod]
    public void Plus_TwoLargeNegatives_OverflowToFloat()
    {
        MillerValue sum = MillerArithmetic.Plus(MillerValue.FromInt(-long.MaxValue), MillerValue.FromInt(-long.MaxValue));

        Assert.AreEqual("-18446744073709552000", sum.OutputText);
    }

    [TestMethod]
    public void Plus_IntAndFloat_GivesFloat()
    {
        MillerValue sum = MillerArithmetic.Plus(MillerValue.FromFloat(1.5), MillerValue.FromInt(2));

        Assert.AreEqual("3.5", sum.OutputText);
    }

    [TestMethod]
    public void Plus_IntAndMap_IsAbsent()
    {
        MillerValue sum = MillerArithmetic.Plus(MillerValue.FromInt(3), MillerValue.FromMap(new MillerMap()));

        Assert.AreEqual(MillerValueKind.Absent, sum.Kind);
    }

    [TestMethod]
    public void Plus_EmptyAndEmpty_IsEmpty()
    {
        MillerValue sum = MillerArithmetic.Plus(MillerValue.Empty, MillerValue.Empty);

        Assert.AreEqual(MillerValueKind.Empty, sum.Kind);
    }

    [TestMethod]
    public void Plus_NullAndNull_IsNull()
    {
        MillerValue sum = MillerArithmetic.Plus(MillerValue.Null, MillerValue.Null);

        Assert.AreEqual(MillerValueKind.Null, sum.Kind);
    }

    [TestMethod]
    public void Plus_IntAndString_IsError()
    {
        MillerValue sum = MillerArithmetic.Plus(MillerValue.FromInt(3), MillerValue.FromString("abc"));

        Assert.AreEqual("(error)", sum.OutputText);
    }

    [TestMethod]
    public void Minus_MostNegativeMinusOne_OverflowsToFloat()
    {
        MillerValue difference = MillerArithmetic.Minus(MillerValue.FromInt(-long.MaxValue), MillerValue.FromInt(2));

        Assert.AreEqual("-9223372036854776000", difference.OutputText);
    }

    [TestMethod]
    public void Minus_LargestMinusMinusOne_OverflowsToFloat()
    {
        MillerValue difference = MillerArithmetic.Minus(MillerValue.FromInt(long.MaxValue), MillerValue.FromInt(-1));

        Assert.AreEqual("9223372036854776000", difference.OutputText);
    }

    [TestMethod]
    public void Minus_ZeroMinusMostNegative_WrapsAsGo()
    {
        MillerValue difference = MillerArithmetic.Minus(MillerValue.FromInt(0), MillerValue.FromInt(MinInt));

        Assert.AreEqual("-9223372036854775808", difference.OutputText);
    }

    [TestMethod]
    public void Minus_IntAndFloat_GivesFloat()
    {
        MillerValue difference = MillerArithmetic.Minus(MillerValue.FromInt(3), MillerValue.FromFloat(4.5));

        Assert.AreEqual("-1.5", difference.OutputText);
    }

    [TestMethod]
    public void Minus_EmptyMinusInt_IsTheNegation()
    {
        MillerValue difference = MillerArithmetic.Minus(MillerValue.Empty, MillerValue.FromInt(3));

        Assert.AreEqual("-3", difference.OutputText);
    }

    [TestMethod]
    public void Minus_EmptyMinusMostNegative_OverflowsToFloat()
    {
        MillerValue difference = MillerArithmetic.Minus(MillerValue.Empty, MillerValue.FromInt(MinInt));

        Assert.AreEqual("9223372036854776000", difference.OutputText);
    }

    [TestMethod]
    public void Minus_EmptyMinusFloat_IsTheNegation()
    {
        MillerValue difference = MillerArithmetic.Minus(MillerValue.Empty, MillerValue.FromFloat(2.5));

        Assert.AreEqual("-2.5", difference.OutputText);
    }

    [TestMethod]
    public void Times_IntOverflow_GivesFloat()
    {
        MillerValue product = MillerArithmetic.Times(MillerValue.FromInt(long.MaxValue), MillerValue.FromInt(2));

        Assert.AreEqual("18446744073709552000", product.OutputText);
    }

    [TestMethod]
    public void Times_LargeIntsBelowTheLimit_StayInt()
    {
        MillerValue product = MillerArithmetic.Times(MillerValue.FromInt(3037000499), MillerValue.FromInt(3037000499));

        Assert.AreEqual("9223372030926249001", product.OutputText);
    }

    [TestMethod]
    public void Times_FloatAndInt_GivesFloat()
    {
        MillerValue product = MillerArithmetic.Times(MillerValue.FromFloat(2.5), MillerValue.FromInt(4));

        Assert.AreEqual("10", product.OutputText);
        Assert.AreEqual(MillerValueKind.Float, product.Kind);
    }

    [TestMethod]
    [DataRow(6L, 3L, "2", MillerValueKind.Int)]
    [DataRow(7L, 2L, "3.5", MillerValueKind.Float)]
    [DataRow(1L, 0L, "+Inf", MillerValueKind.Float)]
    [DataRow(-1L, 0L, "-Inf", MillerValueKind.Float)]
    [DataRow(0L, 0L, "NaN", MillerValueKind.Float)]
    [DataRow(long.MinValue, -1L, "9223372036854776000", MillerValueKind.Float)]
    public void Divide_Ints_AreExactOrFloat(long dividend, long divisor, string expected, MillerValueKind kind)
    {
        MillerValue quotient = MillerArithmetic.Divide(MillerValue.FromInt(dividend), MillerValue.FromInt(divisor));

        Assert.AreEqual(expected, quotient.OutputText);
        Assert.AreEqual(kind, quotient.Kind);
    }

    [TestMethod]
    public void Divide_FloatByInt_GivesFloat()
    {
        MillerValue quotient = MillerArithmetic.Divide(MillerValue.FromFloat(7.5), MillerValue.FromInt(2));

        Assert.AreEqual("3.75", quotient.OutputText);
    }

    [TestMethod]
    public void Divide_NullByInt_IsIntZero()
    {
        MillerValue quotient = MillerArithmetic.Divide(MillerValue.Null, MillerValue.FromInt(3));

        Assert.AreEqual(MillerValueKind.Int, quotient.Kind);
        Assert.AreEqual(0L, quotient.IntValue);
    }

    [TestMethod]
    public void Divide_NullByFloat_IsFloatZero()
    {
        MillerValue quotient = MillerArithmetic.Divide(MillerValue.Null, MillerValue.FromFloat(2.5));

        Assert.AreEqual(MillerValueKind.Float, quotient.Kind);
        Assert.AreEqual("0", quotient.OutputText);
    }

    [TestMethod]
    [DataRow(true, false, "false")]
    [DataRow(false, true, "false")]
    public void Min_Booleans_IsFalseFirst(bool left, bool right, string expected)
    {
        MillerValue minimum = MillerArithmetic.Min(MillerValue.FromBoolean(left), MillerValue.FromBoolean(right));

        Assert.AreEqual(expected, minimum.OutputText);
    }

    [TestMethod]
    [DataRow(true, false, "true")]
    [DataRow(false, true, "true")]
    public void Max_Booleans_IsTrue(bool left, bool right, string expected)
    {
        MillerValue maximum = MillerArithmetic.Max(MillerValue.FromBoolean(left), MillerValue.FromBoolean(right));

        Assert.AreEqual(expected, maximum.OutputText);
    }

    [TestMethod]
    [DataRow("abc", "abd", "abc", "abd")]
    [DataRow("abd", "abc", "abc", "abd")]
    public void MinAndMax_Strings_CompareLexically(string left, string right, string expectedMinimum, string expectedMaximum)
    {
        MillerValue a = MillerValue.FromString(left);
        MillerValue b = MillerValue.FromString(right);

        MillerValue minimum = MillerArithmetic.Min(a, b);
        MillerValue maximum = MillerArithmetic.Max(a, b);

        Assert.AreEqual(expectedMinimum, minimum.OutputText);
        Assert.AreEqual(expectedMaximum, maximum.OutputText);
    }

    [TestMethod]
    public void AbsoluteValue_NegativeFloat_IsPositive()
    {
        MillerValue absolute = MillerArithmetic.AbsoluteValue(MillerValue.FromFloat(-2.5));

        Assert.AreEqual("2.5", absolute.OutputText);
    }

    [TestMethod]
    public void AbsoluteValue_MostNegativeInt_OverflowsToFloat()
    {
        MillerValue absolute = MillerArithmetic.AbsoluteValue(MillerValue.FromInt(MinInt));

        Assert.AreEqual("9223372036854776000", absolute.OutputText);
    }
}
