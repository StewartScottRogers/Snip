using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.In2csv.Json;

namespace Snip.Csvkit.In2csv.UnitTests.Json;

/// <summary>Python's <c>type().__name__</c>, <c>str()</c>, <c>repr()</c> and truth value of decoded JSON values (CPython 3.14).</summary>
[TestClass]
public sealed class PythonValuesTests
{
    [TestMethod]
    public void TypeName_EveryValue_IsCPythonsTypeName()
    {
        object?[] values = [null, true, BigInteger.One, 1.5, PythonDecimal.Parse("1.5"), "s", new PythonDict(), new List<object?>()];

        CollectionAssert.AreEqual(
            new[] { "NoneType", "bool", "int", "float", "decimal.Decimal", "str", "collections.OrderedDict", "list" },
            values.Select(PythonValues.TypeName).ToArray());
    }

    [TestMethod]
    public void Repr_NestedValues_UsesCPython312sOrderedDictForm()
    {
        PythonDict inner = new();
        inner.Set("k", "it's");
        List<object?> value = [null, true, false, new BigInteger(2), 1.0, PythonDecimal.Parse("1.50"), "a", inner, new PythonDict()];

        Assert.AreEqual("[None, True, False, 2, 1.0, Decimal('1.50'), 'a', OrderedDict({'k': \"it's\"}), OrderedDict()]", PythonValues.Repr(value));
        Assert.AreEqual("1.50", PythonValues.Str(PythonDecimal.Parse("1.50")));
        Assert.AreEqual("a", PythonValues.Str("a"));
        Assert.AreEqual("None", PythonValues.Str(null));
    }

    [TestMethod]
    public void IsTrue_EveryValue_FollowsPythonsTruthValue()
    {
        PythonDict full = new();
        full.Set("a", null);
        object?[] falseValues = [null, false, BigInteger.Zero, 0.0, PythonDecimal.Parse("0.00"), string.Empty, new PythonDict(), new List<object?>()];
        object?[] trueValues = [true, BigInteger.One, 0.5, PythonDecimal.Parse("0.01"), "x", full, new List<object?> { null }];

        Assert.IsTrue(falseValues.All(value => !PythonValues.IsTrue(value)));
        Assert.IsTrue(trueValues.All(PythonValues.IsTrue));
    }
}
