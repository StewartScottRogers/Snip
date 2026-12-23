using System.Numerics;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Json;

/// <summary>Python's type names, from CPython 3.14's source.</summary>
[TestClass]
public sealed class PythonTypeNamesTests
{
    public static IEnumerable<object?[]> TypeNames =>
    [
        [null, "NoneType", "NoneType"],
        [true, "bool", "bool"],
        [BigInteger.One, "int", "int"],
        [1.5, "float", "float"],
        ["x", "str", "str"],
        [new List<object?>(), "list", "list"],
        [new PythonDict(), "dict", "dict"],
        [PythonDecimal.Parse("1"), "decimal.Decimal", "Decimal"],
        [new PythonDate(new DateOnly(2026, 1, 2)), "datetime.date", "date"],
        [new PythonDateTime(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified), null), "datetime.datetime", "datetime"],
        [new PythonTimeDelta(0, 5, 0), "datetime.timedelta", "timedelta"],
    ];

    [TestMethod]
    [DynamicData(nameof(TypeNames))]
    public void TypeName_Value_IsCPythonsTpNameAndClassName(object? value, string typeName, string className)
    {
        Assert.AreEqual(typeName, PythonTypeNames.TypeName(value));
        Assert.AreEqual(className, PythonTypeNames.ClassName(value));
    }
}
