using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.In2csv.Json;

namespace Snip.Csvkit.In2csv.UnitTests.Json;

/// <summary>
/// <c>json.loads</c> pinned from CPython 3.14's <c>Lib/json/decoder.py</c> (<c>JSONDecodeError</c>, <c>decode</c>)
/// and the C scanner it runs, <c>Modules/_json.c</c> (each message's <c>raise_errmsg</c> line is cited).
/// </summary>
[TestClass]
public sealed class PythonJsonDecoderTests
{
    [TestMethod]
    [DataRow("", "Expecting value: line 1 column 1 (char 0)", DisplayName = "Empty document (decoder.py line 363)")]
    [DataRow("\uFEFF[]", "Unexpected UTF-8 BOM (decode using utf-8-sig): line 1 column 1 (char 0)", DisplayName = "A byte-order mark (json/__init__.py lines 334-336)")]
    [DataRow("[1] x", "Extra data: line 1 column 5 (char 4)", DisplayName = "Extra data (decoder.py line 348)")]
    [DataRow("{", "Expecting property name enclosed in double quotes: line 1 column 2 (char 1)", DisplayName = "An unclosed object (_json.c line 707)")]
    [DataRow("{\"a\" 1}", "Expecting ':' delimiter: line 1 column 6 (char 5)", DisplayName = "No colon (_json.c line 722)")]
    [DataRow("{\"a\": 1 \"b\"}", "Expecting ',' delimiter: line 1 column 9 (char 8)", DisplayName = "No comma in an object (_json.c line 760)")]
    [DataRow("{\"a\": 1,}", "Illegal trailing comma before end of object: line 1 column 8 (char 7)", DisplayName = "Trailing comma in an object (_json.c line 770)")]
    [DataRow("{\"a\": 1, 2}", "Expecting property name enclosed in double quotes: line 1 column 10 (char 9)", DisplayName = "A key that is not a string")]
    [DataRow("[1,]", "Illegal trailing comma before end of array: line 1 column 3 (char 2)", DisplayName = "Trailing comma in an array (_json.c line 858)")]
    [DataRow("[\n1,\n]", "Illegal trailing comma before end of array: line 2 column 2 (char 3)", DisplayName = "Lines and columns count newlines")]
    [DataRow("[1 2]", "Expecting ',' delimiter: line 1 column 4 (char 3)", DisplayName = "No comma in an array (_json.c line 848)")]
    [DataRow("[", "Expecting value: line 1 column 2 (char 1)", DisplayName = "An unclosed array")]
    [DataRow("[1,", "Expecting value: line 1 column 4 (char 3)", DisplayName = "A truncated array")]
    [DataRow("\"a\u0001\"", "Invalid control character at: line 1 column 3 (char 2)", DisplayName = "A control character in a string (_json.c line 413)")]
    [DataRow("\"\U0001F600\u0001\"", "Invalid control character at: line 1 column 3 (char 2)", DisplayName = "Positions count code points")]
    [DataRow("\"abc", "Unterminated string starting at: line 1 column 1 (char 0)", DisplayName = "An unterminated string (_json.c line 433)")]
    [DataRow("\"a\\", "Unterminated string starting at: line 1 column 1 (char 0)", DisplayName = "A backslash at the end (_json.c line 449)")]
    [DataRow("\"\\x\"", "Invalid \\escape: line 1 column 2 (char 1)", DisplayName = "An unknown escape (_json.c line 468)")]
    [DataRow("\"\\u12\"", "Invalid \\uXXXX escape: line 1 column 3 (char 2)", DisplayName = "A short \\u escape (_json.c line 477)")]
    [DataRow("\"\\u12G4\"", "Invalid \\uXXXX escape: line 1 column 3 (char 2)", DisplayName = "A bad hex digit (_json.c line 495)")]
    [DataRow("\"\\ud83d\\uZZZZ\"", "Invalid \\uXXXX escape: line 1 column 9 (char 8)", DisplayName = "A bad hex digit in the low surrogate (_json.c line 520)")]
    [DataRow("-", "Expecting value: line 1 column 1 (char 0)", DisplayName = "A lone minus")]
    [DataRow("-x", "Expecting value: line 1 column 1 (char 0)", DisplayName = "A minus then no digit")]
    [DataRow("nul", "Expecting value: line 1 column 1 (char 0)", DisplayName = "A truncated literal")]
    [DataRow("{\"a\": 1", "Expecting ',' delimiter: line 1 column 8 (char 7)", DisplayName = "An object ending after a value")]
    [DataRow("[1", "Expecting ',' delimiter: line 1 column 3 (char 2)", DisplayName = "An array ending after a value")]
    [DataRow("{\"a\"", "Expecting ':' delimiter: line 1 column 5 (char 4)", DisplayName = "An object ending after a key")]
    [DataRow("{\"a\": 1,", "Expecting property name enclosed in double quotes: line 1 column 9 (char 8)", DisplayName = "An object ending after a comma")]
    [DataRow("1e-", "Extra data: line 1 column 2 (char 1)", DisplayName = "An exponent sign with no digits is backtracked")]
    [DataRow("1ex", "Extra data: line 1 column 2 (char 1)", DisplayName = "An e then a letter is backtracked")]
    [DataRow("\"\\u00\u00E99\"", "Invalid \\uXXXX escape: line 1 column 3 (char 2)", DisplayName = "A non-ASCII hex digit")]
    [DataRow("01", "Extra data: line 1 column 2 (char 1)", DisplayName = "A leading zero ends the number")]
    [DataRow("1e", "Extra data: line 1 column 2 (char 1)", DisplayName = "An e with no digits is backtracked")]
    [DataRow("1.", "Extra data: line 1 column 2 (char 1)", DisplayName = "A point with no digits")]
    public void Loads_Invalid_RaisesJsonDecodeError(string document, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonJsonDecoder.Loads(document, floatsAsDecimals: true));

        Assert.AreEqual("json.decoder.JSONDecodeError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [DataRow("\"\\\"\\\\\\/\\b\\f\\n\\r\\t\"", "\"\\/\b\f\n\r\t", DisplayName = "Named escapes")]
    [DataRow("\"\\u0041\\u00e9\"", "A\u00E9", DisplayName = "\\u escapes")]
    [DataRow("\"\\u00C9\\u00c9\"", "\u00C9\u00C9", DisplayName = "Upper- and lower-case hex digits")]
    [DataRow("\"\\ud83d\\ude00\"", "\U0001F600", DisplayName = "A surrogate pair is joined")]
    [DataRow("\"x\\ny\"", "x\ny", DisplayName = "Text around an escape")]
    [DataRow(" \"\U0001F600\" ", "\U0001F600", DisplayName = "Whitespace around a document")]
    public void Loads_String_Unescapes(string document, string expected)
    {
        Assert.AreEqual(expected, PythonJsonDecoder.Loads(document, floatsAsDecimals: true));
    }

    [TestMethod]
    public void Loads_HighSurrogateWithoutLowSurrogate_StaysAlone()
    {
        Assert.AreEqual("\uD83DA", (string)PythonJsonDecoder.Loads("\"\\ud83d\\u0041\"", floatsAsDecimals: true)!);
        Assert.AreEqual("\uD83D", (string)PythonJsonDecoder.Loads("\"\\ud83d\"", floatsAsDecimals: true)!);
    }

    [TestMethod]
    public void Loads_Literals_AreNoneBoolsAndFloats()
    {
        List<object?> values = (List<object?>)PythonJsonDecoder.Loads("[null, true, false, NaN, Infinity, -Infinity]", floatsAsDecimals: true)!;

        CollectionAssert.AreEqual(new object?[] { null, true, false, double.NaN, double.PositiveInfinity, double.NegativeInfinity }, values);
    }

    [TestMethod]
    [DataRow("1.5e3", true, "1.5E+3", DisplayName = "A real number is a Decimal under parse_float=Decimal")]
    [DataRow("-0.0", true, "-0.0", DisplayName = "A negative zero Decimal")]
    [DataRow("1E+2", true, "1E+2", DisplayName = "An exponent alone makes a real number")]
    [DataRow("1.5", false, "1.5", DisplayName = "A real number is a float otherwise")]
    [DataRow("1e-5", true, "0.00001", DisplayName = "A negative exponent")]
    [DataRow("1E+5", true, "1E+5", DisplayName = "A capital E and a plus sign")]
    [DataRow("-12", true, "-12", DisplayName = "An integer is an int")]
    public void Loads_Number_TakesItsPythonType(string document, bool floatsAsDecimals, string expected)
    {
        object? value = PythonJsonDecoder.Loads(document, floatsAsDecimals);

        Assert.AreEqual(expected, PythonValues.Str(value));
        Assert.IsInstanceOfType(value, document.Contains('.') || document.Contains('E') || document.Contains('e') ? (floatsAsDecimals ? typeof(PythonDecimal) : typeof(double)) : typeof(BigInteger));
    }

    [TestMethod]
    public void Loads_Object_KeepsFirstPlaceAndLastValue()
    {
        PythonJsonObject value = (PythonJsonObject)PythonJsonDecoder.Loads("{ \"a\" : 1 , \"b\":[ ], \"a\": { } }", floatsAsDecimals: true)!;

        CollectionAssert.AreEqual(new[] { "a", "b" }, value.Keys.ToArray());
        Assert.IsInstanceOfType<PythonJsonObject>(value.Get("a"));
        Assert.IsEmpty((List<object?>)value.Get("b")!);
        Assert.IsEmpty((List<object?>)PythonJsonDecoder.Loads("[ ]", floatsAsDecimals: true)!);
        Assert.AreEqual(0, ((PythonJsonObject)PythonJsonDecoder.Loads("{ }", floatsAsDecimals: true)!).Count);
    }

    [TestMethod]
    public void Loads_DeepNesting_RaisesRecursionError()
    {
        string array = new string('[', PythonJsonDecoder.MaximumDepth + 1);
        string accepted = new string('[', PythonJsonDecoder.MaximumDepth) + new string(']', PythonJsonDecoder.MaximumDepth);

        PythonException arrayError = Assert.ThrowsExactly<PythonException>(() => PythonJsonDecoder.Loads(array, floatsAsDecimals: true));
        PythonException objectError = Assert.ThrowsExactly<PythonException>(() => PythonJsonDecoder.Loads(string.Concat(Enumerable.Repeat("{\"a\":", PythonJsonDecoder.MaximumDepth + 1)), floatsAsDecimals: true));

        Assert.AreEqual("maximum recursion depth exceeded while decoding a JSON array from a unicode string", arrayError.Message);
        Assert.AreEqual("RecursionError", arrayError.TypeName);
        Assert.AreEqual("maximum recursion depth exceeded while decoding a JSON object from a unicode string", objectError.Message);
        Assert.IsInstanceOfType<List<object?>>(PythonJsonDecoder.Loads(accepted, floatsAsDecimals: true));
    }

    [TestMethod]
    public void Loads_IntegerPastTheDigitLimit_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonJsonDecoder.Loads("-" + new string('1', 4301), floatsAsDecimals: true));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("Exceeds the limit (4300 digits) for integer string conversion: value has 4301 digits; use sys.set_int_max_str_digits() to increase the limit", error.Message);
        Assert.AreEqual(BigInteger.Parse(new string('9', 4300)), PythonJsonDecoder.Loads(new string('9', 4300), floatsAsDecimals: true));
    }
}
