using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.UnitTests.Values;

/// <summary>Python's <c>==</c>, <c>&lt;</c> and <c>&gt;</c> over JSON values (CPython 3.14's <c>Objects/object.c</c>, <c>listobject.c</c>, <c>floatobject.c</c>).</summary>
[TestClass]
public sealed class PythonComparisonTests
{
    public static IEnumerable<object?[]> LessCases =>
    [
        [BigInteger.One, new BigInteger(2), true],
        [1.5, 2.5, true],
        [double.NaN, 1.0, false],
        [new BigInteger(2), 2.5, true],
        [2.5, new BigInteger(2), false],
        [new BigInteger(3), 3.0, false],
        [false, true, true],
        [BigInteger.One, double.PositiveInfinity, true],
        [BigInteger.One, double.NaN, false],
        ["a", "b", true],
        ["ab", "a", false],
        ["\uFFFF", "\U0001F600", true],
        [new List<object?> { BigInteger.One, "x" }, new List<object?> { BigInteger.One, "y" }, true],
        [new List<object?> { BigInteger.One }, new List<object?> { BigInteger.One, BigInteger.Zero }, true],
        [new List<object?> { 2.0 }, new List<object?> { BigInteger.One }, false],
    ];

    [TestMethod]
    [DynamicData(nameof(LessCases))]
    public void Less_Pair_ComparesAsPythonDoes(object? left, object? right, bool expected)
    {
        Assert.AreEqual(expected, PythonComparison.Less(left, right));
    }

    [TestMethod]
    public void Greater_Numbers_ComparesAsPythonDoes()
    {
        Assert.IsTrue(PythonComparison.Greater(3.0, BigInteger.One));
        Assert.IsFalse(PythonComparison.Greater(double.NaN, 1.0));
        Assert.IsTrue(PythonComparison.Greater(new BigInteger(-2), -2.5));
    }

    [TestMethod]
    [DataRow("<", DisplayName = "Less")]
    [DataRow(">", DisplayName = "Greater")]
    public void Order_UnorderedTypes_RaisesTypeError(string operation)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => _ = operation == "<" ? PythonComparison.Less(BigInteger.One, "a") : PythonComparison.Greater(null, 1.0));

        Assert.AreEqual("TypeError", error.TypeName);
        Assert.AreEqual(
            operation == "<" ? "'<' not supported between instances of 'int' and 'str'" : "'>' not supported between instances of 'NoneType' and 'float'",
            error.Message);
    }

    [TestMethod]
    public void AreEqual_Values_ComparesAsPythonDoes()
    {
        PythonDict first = new();
        first.Set("a", BigInteger.One);
        PythonDict same = new();
        same.Set("a", 1.0);
        PythonDict other = new();
        other.Set("b", BigInteger.One);
        PythonDict longer = new();
        longer.Set("a", BigInteger.One);
        longer.Set("b", BigInteger.One);

        Assert.IsTrue(PythonComparison.AreEqual(null, null));
        Assert.IsTrue(PythonComparison.AreEqual(true, BigInteger.One));
        Assert.IsFalse(PythonComparison.AreEqual("1", BigInteger.One));
        Assert.IsTrue(PythonComparison.AreEqual(new List<object?> { "x" }, new List<object?> { "x" }));
        Assert.IsFalse(PythonComparison.AreEqual(new List<object?> { "x" }, new List<object?>()));
        Assert.IsTrue(PythonComparison.AreEqual(first, same));
        Assert.IsFalse(PythonComparison.AreEqual(first, other));
        Assert.IsFalse(PythonComparison.AreEqual(first, longer));
        Assert.IsFalse(PythonComparison.AreEqual(null, BigInteger.Zero));
    }
}
