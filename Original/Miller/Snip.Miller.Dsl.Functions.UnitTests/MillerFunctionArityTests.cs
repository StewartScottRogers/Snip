namespace Snip.Miller.Dsl.Functions;

[TestClass]
public sealed class MillerFunctionArityTests
{
    [TestMethod]
    [DataRow(2, "mlr: function strlen invoked with 2 arguments; expected 1")]
    [DataRow(0, "mlr: function strlen invoked with 0 arguments; expected 1")]
    public void DescribeArgumentCountError_FixedArityWrongCount_GivesMillersMessage(int count, string expected)
    {
        string? message = MillerFunctionArity.Fixed(1).DescribeArgumentCountError("strlen", count);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    public void DescribeArgumentCountError_FixedArityOneArgument_SaysArgumentInTheSingular()
    {
        string? message = MillerFunctionArity.Fixed(0).DescribeArgumentCountError("systime", 1);

        Assert.AreEqual("mlr: function systime invoked with 1 argument; expected 0", message);
    }

    [TestMethod]
    public void DescribeArgumentCountError_FixedArityRightCount_GivesNull()
    {
        Assert.IsNull(MillerFunctionArity.Fixed(2).DescribeArgumentCountError("strptime", 2));
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(4)]
    public void DescribeArgumentCountError_MultipleArityWrongCount_GivesMillersNameNotFoundAtCst(int count)
    {
        string? message = MillerFunctionArity.OneOf(2, 3).DescribeArgumentCountError("strftime_local", count);

        Assert.AreEqual("mlr: at CST BuildMultipleArityFunctionCallsiteNode: function name not found: strftime_local", message);
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(3)]
    public void DescribeArgumentCountError_MultipleArityListedCount_GivesNull(int count)
    {
        Assert.IsNull(MillerFunctionArity.OneOf(2, 3).DescribeArgumentCountError("strftime_local", count));
    }

    [TestMethod]
    public void DescribeArgumentCountError_RangeBelowMinimum_GivesMillersMinimumMessage()
    {
        string? message = MillerFunctionArity.Range(1, 2).DescribeArgumentCountError("sort", 0);

        Assert.AreEqual("mlr: function sort takes minimum argument count 1; got 0", message);
    }

    [TestMethod]
    public void DescribeArgumentCountError_RangeAboveMaximum_GivesMillersMaximumMessage()
    {
        string? message = MillerFunctionArity.Range(1, 2).DescribeArgumentCountError("sort", 3);

        Assert.AreEqual("mlr: function sort takes maximum argument count 2; got 3", message);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    public void DescribeArgumentCountError_RangeWithinBounds_GivesNull(int count)
    {
        Assert.IsNull(MillerFunctionArity.Range(1, 2).DescribeArgumentCountError("sort", count));
    }

    [TestMethod]
    public void DescribeArgumentCountError_VariadicBelowMinimum_GivesMillersMinimumMessage()
    {
        string? message = MillerFunctionArity.Variadic(1).DescribeArgumentCountError("mapexcept", 0);

        Assert.AreEqual("mlr: function mapexcept takes minimum argument count 1; got 0", message);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(100)]
    public void DescribeArgumentCountError_VariadicAnyCount_GivesNull(int count)
    {
        Assert.IsNull(MillerFunctionArity.Variadic(0).DescribeArgumentCountError("min", count));
    }

    [TestMethod]
    public void ToString_EachKind_GivesMillersArgsText()
    {
        string[] texts =
        [
            MillerFunctionArity.Fixed(3).ToString(),
            MillerFunctionArity.OneOf(1, 2, 3).ToString(),
            MillerFunctionArity.Range(1, 2).ToString(),
            MillerFunctionArity.Variadic(0).ToString(),
        ];

        CollectionAssert.AreEqual(new[] { "3", "1,2,3", "1-2", "variadic" }, texts);
    }

    [TestMethod]
    public void OneOf_NullCounts_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerFunctionArity.OneOf(null!));
    }
}
