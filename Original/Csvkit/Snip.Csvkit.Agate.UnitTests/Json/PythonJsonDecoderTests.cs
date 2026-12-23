using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Json;

/// <summary>
/// <c>json.loads</c>, pinned from CPython 3.14's <c>Modules/_json.c</c> (the C scanner <c>loads</c> uses) and
/// <c>Lib/json/decoder.py</c>; each result is shown re-encoded by <see cref="PythonJsonEncoder"/>.
/// </summary>
[TestClass]
public sealed class PythonJsonDecoderTests
{
    [TestMethod]
    [DataRow("{\"a\": [1, 2.5, -3e2, true, false, null], \"b\": {}}", "{\"a\": [1, 2.5, -300.0, true, false, null], \"b\": {}}", DisplayName = "Every kind of value; an exponent makes a float")]
    [DataRow(" \t\r\n[ ] \n", "[]", DisplayName = "Whitespace around and inside an empty array")]
    [DataRow("{ }", "{}", DisplayName = "An empty object with whitespace")]
    [DataRow("[1 , 2 ]", "[1, 2]", DisplayName = "Whitespace before commas and brackets")]
    [DataRow("{\"a\" : 1 , \"b\":2}", "{\"a\": 1, \"b\": 2}", DisplayName = "Whitespace around the colon and comma")]
    [DataRow("{\"a\": 1, \"a\": 2}", "{\"a\": 2}", DisplayName = "A repeated key keeps the last value")]
    [DataRow("\"\\\"\\\\\\/\\b\\f\\n\\r\\t\\u00e9\\u00C9\\ud83d\\ude00\"", "\"\\\"\\\\/\\b\\f\\n\\r\\t\u00e9\u00c9\ud83d\ude00\"", DisplayName = "Every escape, and a surrogate pair joined (_json.c lines 455-527)")]
    [DataRow("[NaN, Infinity, -Infinity]", "[NaN, Infinity, -Infinity]", DisplayName = "The named constants")]
    [DataRow("[-0, 0.5, 1E5, 2e-3, 3E+1]", "[0, 0.5, 100000.0, 0.002, 30.0]", DisplayName = "Numbers: -0 is the int 0")]
    [DataRow("123456789012345678901234567890", "123456789012345678901234567890", DisplayName = "A big integer stays exact")]
    [DataRow("\"\ud83d\ude00\"", "\"\ud83d\ude00\"", DisplayName = "A character outside the BMP")]
    public void Loads_Json_ReadsAsCPythonDoes(string json, string expected)
    {
        object? value = PythonJsonDecoder.Loads(json, floatsAsDecimals: false);

        Assert.AreEqual(expected, Encode(value));
    }

    [TestMethod]
    [DataRow("\"\\ud83dx\"", "x", DisplayName = "A high surrogate with nothing after it stays alone")]
    [DataRow("\"\\ud83d\\u0041\"", "A", DisplayName = "A high surrogate before a non-surrogate escape stays alone")]
    public void Loads_LoneHighSurrogate_KeepsItAsOneUnit(string json, string after)
    {
        object? value = PythonJsonDecoder.Loads(json, floatsAsDecimals: false);

        Assert.AreEqual("\uD83D" + after, value);
    }

    [TestMethod]
    [DataRow("", "Expecting value: line 1 column 1 (char 0)", DisplayName = "Empty text")]
    [DataRow("\n\n x", "Expecting value: line 3 column 2 (char 3)", DisplayName = "Line and column count from the last newline")]
    [DataRow("\"\ud83d\ude00\" x", "Extra data: line 1 column 5 (char 4)", DisplayName = "Positions count code points")]
    [DataRow("1e", "Extra data: line 1 column 2 (char 1)", DisplayName = "An exponent with no digit is left behind")]
    [DataRow("1e+", "Extra data: line 1 column 2 (char 1)", DisplayName = "An exponent sign with no digit is left behind")]
    [DataRow("1.", "Extra data: line 1 column 2 (char 1)", DisplayName = "A point with no digit is left behind")]
    [DataRow("01", "Extra data: line 1 column 2 (char 1)", DisplayName = "A leading zero ends the integer")]
    [DataRow("-", "Expecting value: line 1 column 1 (char 0)", DisplayName = "A lone minus")]
    [DataRow("-x", "Expecting value: line 1 column 1 (char 0)", DisplayName = "A minus with no digit")]
    [DataRow("-Infinit", "Expecting value: line 1 column 1 (char 0)", DisplayName = "-Infinity cut short")]
    [DataRow("nul", "Expecting value: line 1 column 1 (char 0)", DisplayName = "null cut short")]
    [DataRow("tru", "Expecting value: line 1 column 1 (char 0)", DisplayName = "true cut short")]
    [DataRow("nulx", "Expecting value: line 1 column 1 (char 0)", DisplayName = "null misspelt")]
    [DataRow("\"ab", "Unterminated string starting at: line 1 column 1 (char 0)", DisplayName = "A string with no closing quote")]
    [DataRow("\"ab\\", "Unterminated string starting at: line 1 column 1 (char 0)", DisplayName = "A string ending in a backslash")]
    [DataRow("\"a\\x\"", "Invalid \\escape: line 1 column 3 (char 2)", DisplayName = "An unknown escape, at its backslash")]
    [DataRow("\"\\u12\"", "Invalid \\uXXXX escape: line 1 column 3 (char 2)", DisplayName = "A \\u escape too near the end")]
    [DataRow("\"\\u12zz\"", "Invalid \\uXXXX escape: line 1 column 3 (char 2)", DisplayName = "A \\u escape with a bad digit")]
    [DataRow("\"\\u12\U00010030x\"", "Invalid \\uXXXX escape: line 1 column 3 (char 2)", DisplayName = "A \\u escape with an astral character, never read as a digit")]
    [DataRow("\"\\ud83d\\u12zz\"", "Invalid \\uXXXX escape: line 1 column 9 (char 8)", DisplayName = "A bad second half of a surrogate pair")]
    [DataRow("\"a\tb\"", "Invalid control character at: line 1 column 3 (char 2)", DisplayName = "A raw control character (strict)")]
    [DataRow("{", "Expecting property name enclosed in double quotes: line 1 column 2 (char 1)", DisplayName = "An unclosed object")]
    [DataRow("{1: 2}", "Expecting property name enclosed in double quotes: line 1 column 2 (char 1)", DisplayName = "A key that is not a string")]
    [DataRow("{\"a\" 1}", "Expecting ':' delimiter: line 1 column 6 (char 5)", DisplayName = "No colon")]
    [DataRow("{\"a\"", "Expecting ':' delimiter: line 1 column 5 (char 4)", DisplayName = "Nothing after a key")]
    [DataRow("{\"a\": }", "Expecting value: line 1 column 7 (char 6)", DisplayName = "No value")]
    [DataRow("{\"a\": 1 \"b\"}", "Expecting ',' delimiter: line 1 column 9 (char 8)", DisplayName = "No comma between items")]
    [DataRow("{\"a\": 1", "Expecting ',' delimiter: line 1 column 8 (char 7)", DisplayName = "An object cut short")]
    [DataRow("{\"a\": 1,}", "Illegal trailing comma before end of object: line 1 column 8 (char 7)", DisplayName = "A trailing comma in an object")]
    [DataRow("{\"a\": 1, 2}", "Expecting property name enclosed in double quotes: line 1 column 10 (char 9)", DisplayName = "A second key that is not a string")]
    [DataRow("{\"a\": 1,", "Expecting property name enclosed in double quotes: line 1 column 9 (char 8)", DisplayName = "An object cut short after a comma")]
    [DataRow("[", "Expecting value: line 1 column 2 (char 1)", DisplayName = "An unclosed array")]
    [DataRow("[1 2]", "Expecting ',' delimiter: line 1 column 4 (char 3)", DisplayName = "No comma in an array")]
    [DataRow("[1", "Expecting ',' delimiter: line 1 column 3 (char 2)", DisplayName = "An array cut short")]
    [DataRow("[1,]", "Illegal trailing comma before end of array: line 1 column 3 (char 2)", DisplayName = "A trailing comma in an array")]
    [DataRow("\uFEFF[]", "Unexpected UTF-8 BOM (decode using utf-8-sig): line 1 column 1 (char 0)", DisplayName = "A byte-order mark (json/__init__.py lines 334-336)")]
    [DataRow("[\n1,\n]", "Illegal trailing comma before end of array: line 2 column 2 (char 3)", DisplayName = "Lines and columns count newlines")]
    [DataRow("[1,", "Expecting value: line 1 column 4 (char 3)", DisplayName = "An array ending after a comma")]
    [DataRow("\"\U0001F600\u0001\"", "Invalid control character at: line 1 column 3 (char 2)", DisplayName = "A control character after an astral one: positions count code points")]
    [DataRow("1e-", "Extra data: line 1 column 2 (char 1)", DisplayName = "A minus exponent sign with no digits is left behind")]
    [DataRow("1ex", "Extra data: line 1 column 2 (char 1)", DisplayName = "An e then a letter is left behind")]
    [DataRow("\"\\u00\u00E99\"", "Invalid \\uXXXX escape: line 1 column 3 (char 2)", DisplayName = "A non-ASCII hex digit")]
    [DataRow("\"\\ud83d\\uZZZZ\"", "Invalid \\uXXXX escape: line 1 column 9 (char 8)", DisplayName = "A second half of a surrogate pair with no hex digit")]
    public void Loads_NotJson_RaisesJsonDecodeError(string json, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonJsonDecoder.Loads(json, floatsAsDecimals: false));

        Assert.AreEqual("json.decoder.JSONDecodeError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void Loads_IntegerOver4300Digits_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonJsonDecoder.Loads("-" + new string('1', 4301), floatsAsDecimals: false));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("Exceeds the limit (4300 digits) for integer string conversion: value has 4301 digits; use sys.set_int_max_str_digits() to increase the limit", error.Message);
    }

    [TestMethod]
    [DataRow("[", "array", DisplayName = "Arrays")]
    [DataRow("{\"a\":", "object", DisplayName = "Objects")]
    public void Loads_NestedPastTheLimit_RaisesRecursionError(string opening, string kind)
    {
        string json = string.Concat(Enumerable.Repeat(opening, PythonJsonDecoder.MaximumDepth + 1));

        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonJsonDecoder.Loads(json, floatsAsDecimals: false));

        Assert.AreEqual("RecursionError", error.TypeName);
        Assert.AreEqual($"maximum recursion depth exceeded while decoding a JSON {kind} from a unicode string", error.Message);
    }

    [TestMethod]
    public void Loads_NestedToTheLimit_Reads()
    {
        string json = new string('[', PythonJsonDecoder.MaximumDepth) + new string(']', PythonJsonDecoder.MaximumDepth);

        object? value = PythonJsonDecoder.Loads(json, floatsAsDecimals: false);

        Assert.IsInstanceOfType<List<object?>>(value);
    }

    [TestMethod]
    [DataRow(null, "NoneType", DisplayName = "None")]
    [DataRow(true, "bool", DisplayName = "A bool")]
    public void Loads_NotAString_RaisesTypeError(object? value, string className)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonJsonDecoder.Loads(value, floatsAsDecimals: false));

        Assert.AreEqual("TypeError", error.TypeName);
        Assert.AreEqual($"the JSON object must be str, bytes or bytearray, not {className}", error.Message);
    }

    [TestMethod]
    public void Loads_Decimal_RaisesTypeErrorNamingDecimal()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonJsonDecoder.Loads(PythonDecimal.Parse("1"), floatsAsDecimals: false));

        Assert.AreEqual("the JSON object must be str, bytes or bytearray, not Decimal", error.Message);
    }

    [TestMethod]
    public void Loads_Literals_AreNoneBoolsAndFloats()
    {
        List<object?> values = (List<object?>)PythonJsonDecoder.Loads("[null, true, false, NaN, Infinity, -Infinity]", floatsAsDecimals: true)!;

        CollectionAssert.AreEqual(new object?[] { null, true, false, double.NaN, double.PositiveInfinity, double.NegativeInfinity }, values);
    }

    [TestMethod]
    [DataRow("1.5e3", "1.5E+3", DisplayName = "A fraction and an exponent")]
    [DataRow("-0.0", "-0.0", DisplayName = "A negative zero")]
    [DataRow("1E+2", "1E+2", DisplayName = "An exponent alone makes a real number")]
    [DataRow("1e-5", "0.00001", DisplayName = "A negative exponent")]
    public void Loads_RealNumberAsDecimal_KeepsItsDigits(string json, string expected)
    {
        object? value = PythonJsonDecoder.Loads(json, floatsAsDecimals: true);

        Assert.AreEqual(expected, Assert.IsInstanceOfType<PythonDecimal>(value).ToString());
    }

    [TestMethod]
    [DataRow(true, DisplayName = "parse_float=Decimal")]
    [DataRow(false, DisplayName = "No parse_float")]
    public void Loads_Integer_IsAnIntWhateverRealNumbersAre(bool floatsAsDecimals)
    {
        Assert.AreEqual(new BigInteger(-12), PythonJsonDecoder.Loads("-12", floatsAsDecimals));
    }

    [TestMethod]
    public void Loads_IntegerOf4300Digits_Reads()
    {
        string digits = new('9', 4300);

        Assert.AreEqual(BigInteger.Parse(digits, CultureInfo.InvariantCulture), PythonJsonDecoder.Loads(digits, floatsAsDecimals: true));
    }

    [TestMethod]
    public void Loads_RepeatedKey_KeepsItsFirstPlaceAndLastValue()
    {
        PythonDict value = Assert.IsInstanceOfType<PythonDict>(PythonJsonDecoder.Loads("{ \"a\" : 1 , \"b\":[ ], \"a\": { } }", floatsAsDecimals: true));

        CollectionAssert.AreEqual(new object?[] { "a", "b" }, value.Keys.ToArray());
        Assert.IsInstanceOfType<PythonDict>(value.Get("a"));
    }

    private static string Encode(object? value)
    {
        using StringWriter output = new();
        new PythonJsonEncoder(output, indent: null, ensureAscii: false, defaultValue: null).Dump(value);
        return output.ToString();
    }
}
