using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.UnitTests.Values;

/// <summary>Python's type names, truth values, <c>float()</c> and <c>repr(timedelta)</c>, from CPython 3.14's source.</summary>
[TestClass]
public sealed class PythonValuesTests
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

    public static IEnumerable<object?[]> Truths =>
    [
        [true, true], [false, false], [0.0, false], [double.NaN, true], ["", false], ["x", true],
        [PythonDecimal.Parse("0.00"), false], [PythonDecimal.Parse("2"), true], [PythonDecimal.Parse("NaN"), true],
        [new PythonTimeDelta(0, 0, 0), false], [new PythonTimeDelta(1, 0, 0), true], [new PythonTimeDelta(0, 1, 0), true], [new PythonTimeDelta(0, 0, 1), true],
        [new PythonDate(new DateOnly(2026, 1, 2)), true],
    ];

    [TestMethod]
    [DynamicData(nameof(TypeNames))]
    public void TypeName_Value_IsCPythonsTpNameAndClassName(object? value, string typeName, string className)
    {
        Assert.AreEqual(typeName, PythonValues.TypeName(value));
        Assert.AreEqual(className, PythonValues.ClassName(value));
    }

    [TestMethod]
    [DynamicData(nameof(Truths))]
    public void IsTrue_Value_IsPythonsTruthValue(object value, bool expected)
    {
        Assert.AreEqual(expected, PythonValues.IsTrue(value));
    }

    [TestMethod]
    public void ToFloat_Values_ConvertAsFloatDoes()
    {
        Assert.AreEqual(-1.5, PythonValues.ToFloat(" -1.5 "));
        Assert.AreEqual(2.5, PythonValues.ToFloat(2.5));
        Assert.AreEqual(1.0, PythonValues.ToFloat(true));
        Assert.AreEqual(0.0, PythonValues.ToFloat(false));
        Assert.AreEqual(0.1, PythonValues.ToFloat(PythonDecimal.Parse("0.1")));
        Assert.AreEqual(double.NegativeInfinity, PythonValues.ToFloat("-inf"));
        Assert.IsTrue(double.IsNaN(PythonValues.ToFloat("NaN")));
    }

    [TestMethod]
    public void ToFloat_Text_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonValues.ToFloat("abc"));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("could not convert string to float: 'abc'", error.Message);
    }

    [TestMethod]
    public void ToFloat_Date_RaisesTypeError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonValues.ToFloat(new PythonDate(new DateOnly(2026, 1, 2))));

        Assert.AreEqual("float() argument must be a string or a real number, not 'datetime.date'", error.Message);
    }

    [TestMethod]
    [DataRow("NaN", double.NaN, DisplayName = "A quiet NaN")]
    [DataRow("Infinity", double.PositiveInfinity, DisplayName = "Infinity")]
    [DataRow("-Infinity", double.NegativeInfinity, DisplayName = "-Infinity")]
    [DataRow("1E+400", double.PositiveInfinity, DisplayName = "Too large for a float")]
    [DataRow("-0", -0.0, DisplayName = "Negative zero")]
    public void DecimalToFloat_Decimal_ConvertsAsFloatDoes(string text, double expected)
    {
        Assert.AreEqual(expected, PythonValues.DecimalToFloat(PythonDecimal.Parse(text)));
    }

    [TestMethod]
    public void DecimalToFloat_SignalingNaN_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonValues.DecimalToFloat(PythonDecimal.Parse("sNaN")));

        Assert.AreEqual("cannot convert signaling NaN to float", error.Message);
    }

    [TestMethod]
    [DataRow(0L, 0L, 0L, "datetime.timedelta(0)", DisplayName = "Zero")]
    [DataRow(1L, 5L, 3L, "datetime.timedelta(days=1, seconds=5, microseconds=3)", DisplayName = "Every field")]
    [DataRow(-1L, 86399L, 0L, "datetime.timedelta(days=-1, seconds=86399)", DisplayName = "Negative")]
    [DataRow(0L, 0L, 7L, "datetime.timedelta(microseconds=7)", DisplayName = "Microseconds only")]
    public void ReprTimeDelta_Fields_LeavesOutTheZeroOnes(long days, long seconds, long microseconds, string expected)
    {
        Assert.AreEqual(expected, PythonValues.ReprTimeDelta(new PythonTimeDelta(days, seconds, microseconds)));
    }
}
