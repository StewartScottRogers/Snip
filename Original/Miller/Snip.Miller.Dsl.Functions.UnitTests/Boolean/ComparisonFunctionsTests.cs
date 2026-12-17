using static Snip.Miller.Dsl.Functions.BooleanFunctions.BooleanTestValues;

namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on mlr 6.24.0 (<c>error</c> stands for <c>!1</c>).</summary>
[TestClass]
public sealed class ComparisonFunctionsTests
{
    [TestMethod]
    [DataRow("1", MillerRelation.Equal, "1", "true")]
    [DataRow("1", MillerRelation.Equal, "1.0", "true")]
    [DataRow("1", MillerRelation.Equal, "\"1\"", "true")]
    [DataRow("\"a\"", MillerRelation.Equal, "\"a\"", "true")]
    [DataRow("true", MillerRelation.Equal, "true", "true")]
    [DataRow("true", MillerRelation.Equal, "1", "false")]
    [DataRow("absent", MillerRelation.Equal, "1", "absent")]
    [DataRow("1", MillerRelation.Equal, "absent", "absent")]
    [DataRow("\"\"", MillerRelation.Equal, "\"\"", "true")]
    [DataRow("\"\"", MillerRelation.Equal, "1", "false")]
    [DataRow("0x10", MillerRelation.Equal, "16", "true")]
    [DataRow("1e3", MillerRelation.Equal, "1000", "true")]
    [DataRow("-0.0", MillerRelation.Equal, "0.0", "true")]
    [DataRow("error", MillerRelation.Equal, "1", "(error)")]
    [DataRow("1", MillerRelation.Equal, "error", "(error)")]
    [DataRow("1", MillerRelation.NotEqual, "2", "true")]
    [DataRow("1", MillerRelation.NotEqual, "absent", "absent")]
    [DataRow("true", MillerRelation.NotEqual, "1", "true")]
    [DataRow("1", MillerRelation.Less, "2", "true")]
    [DataRow("2", MillerRelation.Less, "10", "true")]
    [DataRow("\"2\"", MillerRelation.Less, "\"10\"", "false")]
    [DataRow("\"abc\"", MillerRelation.Less, "1", "false")]
    [DataRow("1", MillerRelation.Less, "\"abc\"", "true")]
    [DataRow("1", MillerRelation.Less, "true", "false")]
    [DataRow("true", MillerRelation.Less, "1", "false")]
    [DataRow("false", MillerRelation.Less, "true", "true")]
    [DataRow("true", MillerRelation.Less, "false", "false")]
    [DataRow("absent", MillerRelation.Less, "1", "absent")]
    [DataRow("1", MillerRelation.Less, "absent", "absent")]
    [DataRow("\"\"", MillerRelation.Less, "1", "true")]
    [DataRow("1.5", MillerRelation.Less, "2", "true")]
    [DataRow("10", MillerRelation.Less, "9.5", "false")]
    [DataRow("0x10", MillerRelation.Less, "\"0x2\"", "true")]
    [DataRow("1.0", MillerRelation.Less, "\"1.5x\"", "true")]
    [DataRow("\"é\"", MillerRelation.Less, "\"z\"", "false")]
    [DataRow("\"Z\"", MillerRelation.Less, "\"a\"", "true")]
    [DataRow("error", MillerRelation.Less, "1", "(error)")]
    [DataRow("absent", MillerRelation.Less, "error", "(error)")]
    [DataRow("1", MillerRelation.LessOrEqual, "1", "true")]
    [DataRow("\"a\"", MillerRelation.LessOrEqual, "\"b\"", "true")]
    [DataRow("1", MillerRelation.Greater, "2", "false")]
    [DataRow("true", MillerRelation.Greater, "false", "true")]
    [DataRow("1", MillerRelation.GreaterOrEqual, "1", "true")]
    [DataRow("true", MillerRelation.GreaterOrEqual, "true", "true")]
    public void Relate_Scalars_GiveMillersAnswer(string left, MillerRelation relation, string right, string expected)
    {
        Assert.AreEqual(expected, Show(ComparisonFunctions.Relate(Read(left), Read(right), relation)));
    }

    [TestMethod]
    public void Relate_Collections_GiveMillersAnswer()
    {
        MillerValue emptyMap = Map();
        MillerValue one = Array(Int(1));

        Assert.AreEqual("true", Show(ComparisonFunctions.Relate(emptyMap, Map(), MillerRelation.Equal)));
        Assert.AreEqual("true", Show(ComparisonFunctions.Relate(Array(Int(1), Int(2)), Array(Int(1), MillerValue.FromFloat(2.0)), MillerRelation.Equal)));
        Assert.AreEqual("true", Show(ComparisonFunctions.Relate(one, Array(Int(2)), MillerRelation.NotEqual)));
        Assert.AreEqual("false", Show(ComparisonFunctions.Relate(Map(("a", Int(1))), Map(("a", Int(1))), MillerRelation.NotEqual)));
        Assert.AreEqual("(error)", Show(ComparisonFunctions.Relate(one, Array(Int(2)), MillerRelation.Less)));
        Assert.AreEqual("(error)", Show(ComparisonFunctions.Relate(emptyMap, Map(), MillerRelation.Greater)));
        Assert.AreEqual("(error)", Show(ComparisonFunctions.Relate(one, one, MillerRelation.LessOrEqual)));
        Assert.AreEqual("(error)", Show(ComparisonFunctions.Relate(emptyMap, Map(), MillerRelation.GreaterOrEqual)));
        Assert.AreEqual("false", Show(ComparisonFunctions.Relate(emptyMap, Int(1), MillerRelation.Less)));
        Assert.AreEqual("false", Show(ComparisonFunctions.Relate(Int(1), emptyMap, MillerRelation.Less)));
        Assert.AreEqual("false", Show(ComparisonFunctions.Relate(one, emptyMap, MillerRelation.Less)));
        Assert.AreEqual("false", Show(ComparisonFunctions.Relate(one, emptyMap, MillerRelation.Equal)));
    }

    [TestMethod]
    [DataRow("1", "2", "-1")]
    [DataRow("2", "1", "1")]
    [DataRow("1", "1", "0")]
    [DataRow("\"a\"", "\"b\"", "-1")]
    [DataRow("1", "\"a\"", "-1")]
    [DataRow("\"a\"", "1", "1")]
    [DataRow("true", "1", "1")]
    [DataRow("1", "true", "-1")]
    [DataRow("true", "\"a\"", "-1")]
    [DataRow("\"a\"", "true", "1")]
    [DataRow("absent", "1", "absent")]
    [DataRow("1", "absent", "absent")]
    [DataRow("absent", "absent", "absent")]
    [DataRow("true", "false", "1")]
    [DataRow("1.5", "1", "1")]
    [DataRow("\"\"", "\"a\"", "-1")]
    [DataRow("error", "absent", "(error)")]
    public void Compare_Scalars_GiveMillersAnswer(string left, string right, string expected)
    {
        Assert.AreEqual(expected, Show(ComparisonFunctions.Compare(Read(left), Read(right))));
    }

    [TestMethod]
    public void Compare_Collections_OrderAfterScalarsArraysBeforeMaps()
    {
        MillerValue one = Array(Int(1));

        Assert.AreEqual("1", Show(ComparisonFunctions.Compare(one, Int(1))));
        Assert.AreEqual("-1", Show(ComparisonFunctions.Compare(Int(1), one)));
        Assert.AreEqual("1", Show(ComparisonFunctions.Compare(Map(), Int(1))));
        Assert.AreEqual("-1", Show(ComparisonFunctions.Compare(one, Map())));
        Assert.AreEqual("1", Show(ComparisonFunctions.Compare(Map(), one)));
        Assert.AreEqual("(error)", Show(ComparisonFunctions.Compare(one, one)));
        Assert.AreEqual("(error)", Show(ComparisonFunctions.Compare(Map(), Map())));
        Assert.AreEqual("-1", Show(ComparisonFunctions.Compare(MillerValue.FromFloat(1.5), Map())));
        Assert.AreEqual("-1", Show(ComparisonFunctions.Compare(MillerValue.Empty, one)));
        Assert.AreEqual("-1", Show(ComparisonFunctions.Compare(MillerValue.True, Map())));
    }

    /// <summary>Measured with <c>n = float("NaN")</c>: <c>n == n</c> false, <c>n &lt;= 1</c> false, <c>n &lt;=&gt; 1</c> 0.</summary>
    [TestMethod]
    public void Relate_NotANumber_FollowsGoFloatComparison()
    {
        MillerValue nan = MillerValue.FromFloat(double.NaN);

        Assert.AreEqual("false", Show(ComparisonFunctions.Relate(nan, nan, MillerRelation.Equal)));
        Assert.AreEqual("false", Show(ComparisonFunctions.Relate(nan, Int(1), MillerRelation.LessOrEqual)));
        Assert.AreEqual("0", Show(ComparisonFunctions.Compare(nan, Int(1))));
    }

    [TestMethod]
    public void Relate_NullOperand_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ComparisonFunctions.Relate(null!, Int(1), MillerRelation.Equal));
        Assert.ThrowsExactly<ArgumentNullException>(() => ComparisonFunctions.Relate(Int(1), null!, MillerRelation.Equal));
        Assert.ThrowsExactly<ArgumentNullException>(() => ComparisonFunctions.Compare(null!, Int(1)));
    }
}
