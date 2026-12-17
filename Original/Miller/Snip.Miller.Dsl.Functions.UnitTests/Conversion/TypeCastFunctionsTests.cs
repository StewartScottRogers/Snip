namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>Miller's <c>boolean</c>, <c>float</c>, <c>int</c>, <c>string</c> and <c>hexfmt</c>. Every expected value was measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...); print ...}'</c>.</summary>
[TestClass]
public sealed class TypeCastFunctionsTests
{
    [TestMethod]
    [DataRow("boolean", "s:true", "boolean true")]
    [DataRow("boolean", "s:false", "boolean false")]
    [DataRow("boolean", "s:yes", "error (error)")]
    [DataRow("boolean", "s:TRUE", "error (error)")]
    [DataRow("boolean", "s:1", "error (error)")]
    [DataRow("boolean", "1", "boolean true")]
    [DataRow("boolean", "0", "boolean false")]
    [DataRow("boolean", "2.5", "boolean true")]
    [DataRow("boolean", "0.0", "boolean false")]
    [DataRow("boolean", "empty", "empty ")]
    [DataRow("boolean", "absent", "absent ")]
    [DataRow("boolean", "map", "error (error)")]
    [DataRow("boolean", "error", "error (error)")]
    [DataRow("boolean", "true", "boolean true")]
    [DataRow("float", "3", "float 3")]
    [DataRow("float", "s:3", "float 3")]
    [DataRow("float", "s:0x10", "error (error)")]
    [DataRow("float", "s:abc", "error (error)")]
    [DataRow("float", "true", "float 1")]
    [DataRow("float", "false", "float 0")]
    [DataRow("float", "empty", "empty ")]
    [DataRow("float", "absent", "absent ")]
    [DataRow("float", "d:1.50", "float 1.50")]
    [DataRow("float", "map", "error (error)")]
    [DataRow("float", "s:1e3", "float 1000")]
    [DataRow("float", "s:1E5", "float 100000")]
    [DataRow("float", "s:-.5", "float -0.5")]
    [DataRow("float", "s:5.", "float 5")]
    [DataRow("float", "s:+3", "float 3")]
    [DataRow("float", "s:017", "float 17")]
    [DataRow("float", "s:Inf", "float +Inf")]
    [DataRow("float", "s:inf", "float +Inf")]
    [DataRow("float", "s:-Infinity", "float -Inf")]
    [DataRow("float", "s:nan", "float NaN")]
    [DataRow("float", "s:NaN", "float NaN")]
    [DataRow("float", "s:+nan", "error (error)")]
    [DataRow("float", "s:infin", "error (error)")]
    [DataRow("float", "s:0x1p4", "float 16")]
    [DataRow("float", "s:-0x1.8p1", "float -3")]
    [DataRow("float", "s:0x1.8", "error (error)")]
    [DataRow("float", "s:0xp1", "error (error)")]
    [DataRow("float", "s:0x1p", "error (error)")]
    [DataRow("float", "s:0x1p1z", "error (error)")]
    [DataRow("float", "s:1_000", "error (error)")]
    [DataRow("float", "s:.", "error (error)")]
    [DataRow("float", "s:1e", "error (error)")]
    [DataRow("float", "s:1e+", "error (error)")]
    [DataRow("float", "s:1e-2", "float 0.01")]
    [DataRow("float", "s:  3", "error (error)")]
    [DataRow("float", "s:1e400", "error (error)")]
    [DataRow("float", "s:-", "error (error)")]
    [DataRow("float", "s:3x", "error (error)")]
    public void Evaluate_UnaryCast_GivesMillersValue(string name, string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate(name, arguments));
    }

    [TestMethod]
    [DataRow("3.7", "int 3")]
    [DataRow("-3.7", "int -3")]
    [DataRow("1e300", "int -9223372036854775808")]
    [DataRow("-1e300", "int -9223372036854775808")]
    [DataRow("d:0x10", "int 0x10")]
    [DataRow("s:0x1F", "int 31")]
    [DataRow("s:0X1f", "int 31")]
    [DataRow("s:-0x10", "int -16")]
    [DataRow("s:0b101", "int 5")]
    [DataRow("s:0B11", "int 3")]
    [DataRow("s:0o17", "int 15")]
    [DataRow("s:0O17", "int 15")]
    [DataRow("s:017", "int 15")]
    [DataRow("s:-017", "int -15")]
    [DataRow("s:0", "int 0")]
    [DataRow("s:08", "error (error)")]
    [DataRow("s:0x", "error (error)")]
    [DataRow("s:-", "error (error)")]
    [DataRow("s:+12", "int 12")]
    [DataRow("s: 12", "error (error)")]
    [DataRow("s:1e3", "error (error)")]
    [DataRow("s:3.7", "error (error)")]
    [DataRow("s:1.", "error (error)")]
    [DataRow("s:1-2", "error (error)")]
    [DataRow("s:abc", "error (error)")]
    [DataRow("s:1_000", "error (error)")]
    [DataRow("s:9223372036854775807", "int 9223372036854775807")]
    [DataRow("s:9223372036854775808", "int -9223372036854775808")]
    [DataRow("s:-9223372036854775808", "int -9223372036854775808")]
    [DataRow("s:-9223372036854775809", "error (error)")]
    [DataRow("s:+9223372036854775808", "error (error)")]
    [DataRow("s:0x8000000000000000", "int -9223372036854775808")]
    [DataRow("s:0xffffffffffffffff", "int -1")]
    [DataRow("s:0x1ffffffffffffffff", "error (error)")]
    [DataRow("s:99999999999999999999", "error (error)")]
    [DataRow("true", "int 1")]
    [DataRow("false", "int 0")]
    [DataRow("empty", "empty ")]
    [DataRow("absent", "absent ")]
    [DataRow("map", "error (error)")]
    [DataRow("error", "error (error)")]
    public void Evaluate_IntOfOneArgument_GivesMillersValue(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("int", arguments));
    }

    [TestMethod]
    [DataRow("s:ff|16", "int 255")]
    [DataRow("s:FF|16", "int 255")]
    [DataRow("s:-ff|16", "int -255")]
    [DataRow("s:0xff|16", "error (error)")]
    [DataRow("s:777|8", "int 511")]
    [DataRow("s:101|2", "int 5")]
    [DataRow("s:12|36", "int 38")]
    [DataRow("s:zz|16", "error (error)")]
    [DataRow("s:ff|1", "error (error)")]
    [DataRow("s:ff|37", "error (error)")]
    [DataRow("s:ff|-2", "error (error)")]
    [DataRow("s:0x1f|0", "int 31")]
    [DataRow("s:0x10|0", "int 16")]
    [DataRow("s:017|0", "int 15")]
    [DataRow("s:1_0|0", "error (error)")]
    [DataRow("3.9|16", "int 3")]
    [DataRow("d:0x10|16", "int 16")]
    [DataRow("true|16", "int 1")]
    [DataRow("false|16", "int 0")]
    [DataRow("s:5|s:a", "error (error)")]
    [DataRow("absent|s:a", "error (error)")]
    [DataRow("empty|16", "empty ")]
    [DataRow("absent|16", "absent ")]
    [DataRow("map|16", "error (error)")]
    public void Evaluate_IntWithBase_GivesMillersValue(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("int", arguments));
    }

    [TestMethod]
    [DataRow("3", "string 3")]
    [DataRow("1.5", "string 1.5")]
    [DataRow("true", "string true")]
    [DataRow("empty", "empty ")]
    [DataRow("absent", "string (absent)")]
    [DataRow("error", "string (error)")]
    [DataRow("Infinity", "string +Inf")]
    [DataRow("0.30000000000000004", "string 0.30000000000000004")]
    [DataRow("map", "string {}")]
    [DataRow("hexfmt|255", "string 0xff")]
    [DataRow("hexfmt|-1", "string 0xffffffffffffffff")]
    [DataRow("hexfmt|0", "string 0x0")]
    [DataRow("hexfmt|1.5", "float 1.5")]
    [DataRow("hexfmt|s:abc", "string abc")]
    [DataRow("hexfmt|empty", "empty ")]
    [DataRow("hexfmt|absent", "absent ")]
    [DataRow("hexfmt|true", "boolean true")]
    public void Evaluate_StringOrHexfmt_GivesMillersValue(string arguments, string expected)
    {
        (string name, string rest) = arguments.StartsWith("hexfmt|", StringComparison.Ordinal) ? ("hexfmt", arguments[7..]) : ("string", arguments);

        Assert.AreEqual(expected, ConversionCalls.Evaluate(name, rest));
    }

    [TestMethod]
    public void Evaluate_StringOfNestedMap_GivesMillersMultilineJson()
    {
        MillerValue map = ConversionCalls.Map(
            ("a", MillerValue.FromInt(1)),
            ("b", ConversionCalls.Map(("c", ConversionCalls.Array(MillerValue.FromInt(1), MillerValue.FromInt(2), ConversionCalls.S("x"))))));

        Assert.AreEqual("string {\n  \"a\": 1,\n  \"b\": {\n    \"c\": [1, 2, \"x\"]\n  }\n}", ConversionCalls.Call("string", map));
    }

    [TestMethod]
    public void Evaluate_StringOfArrayWithCollections_GivesOneElementPerLine()
    {
        MillerValue array = ConversionCalls.Array(MillerValue.FromInt(1), ConversionCalls.Map(("a", MillerValue.FromInt(2))), ConversionCalls.Array());

        Assert.AreEqual("string [\n  1,\n  {\n    \"a\": 2\n  },\n  []\n]", ConversionCalls.Call("string", array));
    }

    [TestMethod]
    public void Evaluate_StringOfNestedArrays_IndentsEachLevel()
    {
        MillerValue array = ConversionCalls.Array(ConversionCalls.Array(MillerValue.FromInt(1), ConversionCalls.Array(MillerValue.FromInt(2), MillerValue.FromInt(3))));

        Assert.AreEqual("string [\n  [\n    1,\n    [2, 3]\n  ]\n]", ConversionCalls.Call("string", array));
    }

    [TestMethod]
    public void Evaluate_StringOfMapWithEscapes_EscapesAsMillersJson()
    {
        MillerValue map = ConversionCalls.Map(
            ("a", ConversionCalls.S("x\"y")),
            ("b", ConversionCalls.S("t\tz\b\f\n\r\u0001")),
            ("c", MillerValue.Empty),
            ("d", ConversionCalls.Map()),
            ("e", ConversionCalls.Array()),
            ("k\"q", MillerValue.True),
            ("f", ConversionCalls.D("1.50")),
            ("g", ConversionCalls.S("é\\")),
            ("h", ConversionCalls.D("0x10")),
            ("i", ConversionCalls.D("+1.5")),
            ("j", MillerValue.Error),
            ("l", MillerValue.Absent));

        Assert.AreEqual(
            "string {\n  \"a\": \"x\\\"y\",\n  \"b\": \"t\\tz\\b\\f\\n\\r\\u0001\",\n  \"c\": \"\",\n  \"d\": {},\n  \"e\": [],\n  \"k\\\"q\": true,\n  \"f\": 1.50,\n  \"g\": \"é\\\\\",\n  \"h\": 16,\n  \"i\": 1.5,\n  \"j\": (error),\n  \"l\": (absent)\n}",
            ConversionCalls.Call("string", map));
    }
}
