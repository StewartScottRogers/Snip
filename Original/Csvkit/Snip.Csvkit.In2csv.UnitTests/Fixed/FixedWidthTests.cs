using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.Fixed;

namespace Snip.Csvkit.In2csv.UnitTests.Fixed;

/// <summary>csvkit 2.2.0's <c>fixed2csv</c>, <c>FixedWidthRowParser</c> and <c>SchemaDecoder</c>, pinned from <c>csvkit/convert/fixed.py</c>.</summary>
[TestClass]
public sealed class FixedWidthTests
{
    [TestMethod]
    [DataRow("column,start\nname,0\n", "A column named \"length\" must exist in the schema file.", DisplayName = "A required column is missing (lines 160-164)")]
    [DataRow("start,length\n", "A column named \"column\" must exist in the schema file.", DisplayName = "column is looked for first")]
    [DataRow("column,start,length\nname,x,5\n", "Error reading schema at line 2: invalid literal for int() with base 10: 'x'", DisplayName = "A start that is not an integer (lines 89-92)")]
    [DataRow("column,start,length\nname,0,5\nage,5\n", "Error reading schema at line 3: list index out of range", DisplayName = "A short row")]
    [DataRow("column,start,length\nname,0,1__0\n", "Error reading schema at line 2: invalid literal for int() with base 10: '1__0'", DisplayName = "Doubled underscores")]
    [DataRow("column,start,length\nname,0,_1\n", "Error reading schema at line 2: invalid literal for int() with base 10: '_1'", DisplayName = "A leading underscore")]
    [DataRow("column,start,length\nname,0,\n", "Error reading schema at line 2: invalid literal for int() with base 10: ''", DisplayName = "An empty length")]
    [DataRow("column,start,length\nname,0,-\n", "Error reading schema at line 2: invalid literal for int() with base 10: '-'", DisplayName = "A lone sign")]
    public void Convert_BadSchema_RaisesValueError(string schema, string message)
    {
        using StringWriter output = new();

        PythonException error = Assert.ThrowsExactly<PythonException>(() => FixedWidthConverter.Convert(["abc\n"], Lines(schema), null, output));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [DataRow("column,start,length\nx,-3,2\n", "abcdef\n", "x\nef\n", DisplayName = "A negative start counts from the end, the newline included")]
    [DataRow("column,start,length\nx,4,99\n", "abcdef\n", "x\nef\n", DisplayName = "A stop past the end is clamped, the newline stripped")]
    [DataRow("column,start,length\nx,5,-2\n", "abcdef\n", "x\n\"\"\n", DisplayName = "A stop before the start is empty")]
    [DataRow("column,start,length\nx,0,2\n", "\U0001F600bc\n", "x\n\U0001F600b\n", DisplayName = "Starts and lengths count code points")]
    [DataRow("column,start,length\nx, +1_0 ,1\n", "0123456789AB\n", "x\nA\n", DisplayName = "int() takes whitespace, a sign and underscores")]
    [DataRow("column,start,length\nx,\u0663,1\n", "0123\n", "x\n3\n", DisplayName = "int() takes any Unicode decimal digit")]
    [DataRow("column,start,length\nx,1,2\ny,-1,2\n", "abc\n", "x,y\nab,\n", DisplayName = "One-based starts are all lowered by one")]
    public void Convert_Schema_CutsAsPythonSlices(string schema, string line, string expected)
    {
        using StringWriter output = new();

        FixedWidthConverter.Convert([line], Lines(schema), null, output);

        Assert.AreEqual(expected, output.ToString());
    }

    [TestMethod]
    public void ParseInt_NegativeNumber_IsNegative()
    {
        Assert.AreEqual(new BigInteger(-12), FixedWidthSchemaDecoder.ParseInt("-12"));
    }

    private static IEnumerable<string> Lines(string text) => PythonTextLines.SplitKeepingLineEnds(text);
}
