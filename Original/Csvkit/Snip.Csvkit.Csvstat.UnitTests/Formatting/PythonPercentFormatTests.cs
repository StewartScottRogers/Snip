using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvstat.Formatting;

namespace Snip.Csvkit.Csvstat.UnitTests.Formatting;

/// <summary>
/// <c>format % args</c> pinned from CPython 3.14's <c>PyUnicode_Format</c> (<c>Objects/unicodeobject.c</c>:
/// <c>unicode_format_arg_parse</c>, <c>unicode_format_arg_format</c>, <c>unicode_format_arg_output</c>,
/// <c>mainformatlong</c>, <c>formatchar</c>), the argument a <c>Decimal</c> (written <c>D:1.5</c>) or a string.
/// </summary>
[TestClass]
public sealed class PythonPercentFormatTests
{
    [TestMethod]
    [DataRow("%s", "D:1.50", "1.50", DisplayName = "%s of a Decimal is str()")]
    [DataRow("%r", "D:1.5", "Decimal('1.5')", DisplayName = "%r of a Decimal")]
    [DataRow("%a", "\u00e9", "'\\xe9'", DisplayName = "%a escapes past ASCII")]
    [DataRow("%a", "\u0100\U0001F600", "'\\u0100\\U0001f600'", DisplayName = "%a with \\u and \\U escapes")]
    [DataRow("%r", "it's", "\"it's\"", DisplayName = "%r of a string")]
    [DataRow("%5s|", "ab", "   ab|", DisplayName = "A width pads on the left")]
    [DataRow("%-5s|", "ab", "ab   |", DisplayName = "- pads on the right")]
    [DataRow("%.1s", "xyz", "x", DisplayName = "A precision cuts %s")]
    [DataRow("%+s", "ab", "ab", DisplayName = "+ does nothing to %s")]
    [DataRow("%05s", "ab", "   ab", DisplayName = "0 does not zero-fill %s")]
    [DataRow("%d", "D:-0.5", "0", DisplayName = "%d truncates toward zero, no sign on 0")]
    [DataRow("%d", "D:-12.9", "-12", DisplayName = "%d of a negative decimal")]
    [DataRow("%i", "D:123.45E+1", "1234", DisplayName = "%i")]
    [DataRow("%u", "D:1E+2", "100", DisplayName = "%u with a positive exponent")]
    [DataRow("%d", "D:0E+2", "0", DisplayName = "%d of a zero with an exponent")]
    [DataRow("%d", "D:0.001", "0", DisplayName = "%d of a fraction")]
    [DataRow("%+05d", "D:42", "+0042", DisplayName = "+ and 0: the sign before the zeroes")]
    [DataRow("% d", "D:7", " 7", DisplayName = "A space flag")]
    [DataRow("%.3d", "D:5", "005", DisplayName = "A precision zero-fills the digits")]
    [DataRow("%-6d|", "D:-3", "-3    |", DisplayName = "- with a sign")]
    [DataRow("%6d", "D:-3", "    -3", DisplayName = "A space-filled width keeps the sign by the digits")]
    [DataRow("%06d", "D:-3", "-00003", DisplayName = "A zero-filled width puts the sign first")]
    [DataRow("%-06d|", "D:-3", "-3    |", DisplayName = "- with 0 still fills spaces on the right")]
    [DataRow("%hd", "D:3", "3", DisplayName = "h is ignored")]
    [DataRow("%e", "D:12345.678", "1.234568e+04", DisplayName = "%e")]
    [DataRow("%10.2f", "D:-1.005", "     -1.00", DisplayName = "%f rounds the binary value")]
    [DataRow("%+.1f", "D:0.25", "+0.2", DisplayName = "An exact tie rounds half to even")]
    [DataRow("%010.3f", "D:-1.5", "-00001.500", DisplayName = "0-filled %f")]
    [DataRow("%-+8.1f|", "D:1.5", "+1.5    |", DisplayName = "- and + with %f")]
    [DataRow("%G", "D:1E+400", "INF", DisplayName = "A decimal past the float range is inf")]
    [DataRow("%#.0f", "D:2", "2.", DisplayName = "# keeps the point")]
    [DataRow("%5c", "a", "    a", DisplayName = "%c of one character, padded")]
    [DataRow("%c", "a", "a", DisplayName = "%c")]
    [DataRow("%.0c", "a", "a", DisplayName = "A precision does not cut %c")]
    [DataRow("a%%b", "", "a%b", DisplayName = "%% is a percent sign")]
    public void Format_OneArgument_FormatsAsPython(string format, string argument, string expected)
    {
        object[] arguments = argument.Length == 0 ? [] : [Argument(argument)];

        Assert.AreEqual(expected, PythonPercentFormat.Format(format, arguments));
    }

    [TestMethod]
    [DataRow("%x", "D:1", "TypeError", "%x format: an integer is required, not decimal.Decimal", DisplayName = "%x of a Decimal")]
    [DataRow("%o", "a", "TypeError", "%o format: an integer is required, not str", DisplayName = "%o of a string")]
    [DataRow("%d", "a", "TypeError", "%d format: a real number is required, not str", DisplayName = "%d of a string")]
    [DataRow("%f", "a", "TypeError", "must be real number, not str", DisplayName = "%f of a string")]
    [DataRow("%c", "ab", "TypeError", "%c requires an int or a unicode character, not a string of length 2", DisplayName = "%c of a longer string")]
    [DataRow("%c", "D:1", "TypeError", "%c requires an int or a unicode character, not decimal.Decimal", DisplayName = "%c of a Decimal")]
    [DataRow("%z", "D:1", "ValueError", "unsupported format character 'z' (0x7a) at index 1", DisplayName = "An unknown conversion")]
    [DataRow("%\u00e9", "D:1", "ValueError", "unsupported format character '?' (0xe9) at index 1", DisplayName = "An unprintable conversion character shows as ?")]
    [DataRow("%5%", "D:1", "ValueError", "unsupported format character '%' (0x25) at index 2", DisplayName = "%5% takes an argument and fails")]
    [DataRow("%lld", "D:1", "ValueError", "unsupported format character 'l' (0x6c) at index 2", DisplayName = "Only one length modifier")]
    [DataRow("%", "D:1", "ValueError", "incomplete format", DisplayName = "A lone %")]
    [DataRow("%-", "D:1", "ValueError", "incomplete format", DisplayName = "Flags only")]
    [DataRow("%5", "D:1", "ValueError", "incomplete format", DisplayName = "A width only")]
    [DataRow("%.", "D:1", "ValueError", "incomplete format", DisplayName = "A point only")]
    [DataRow("%l", "D:1", "ValueError", "incomplete format", DisplayName = "A length modifier only")]
    [DataRow("%(a)s", "D:1", "TypeError", "format requires a mapping", DisplayName = "A mapping key without a mapping")]
    [DataRow("%*d", "D:1", "TypeError", "* wants int", DisplayName = "* takes a Decimal")]
    [DataRow("%.*f", "D:1", "TypeError", "* wants int", DisplayName = ".* takes a Decimal")]
    [DataRow("%*d", "", "TypeError", "not enough arguments for format string", DisplayName = "* with no argument")]
    [DataRow("%s %s", "a", "TypeError", "not enough arguments for format string", DisplayName = "Two conversions, one argument")]
    [DataRow("x", "a", "TypeError", "not all arguments converted during string formatting", DisplayName = "An argument left over")]
    [DataRow("%99999999999999999999d", "D:1", "ValueError", "width too big", DisplayName = "A width past ssize_t")]
    [DataRow("%.99999999999d", "D:1", "ValueError", "precision too big", DisplayName = "A precision past int")]
    [DataRow("%d", "D:1E+5000", "ValueError", "Exceeds the limit (4300 digits) for integer string conversion; use sys.set_int_max_str_digits() to increase the limit", DisplayName = "An int past 4300 digits")]
    public void Format_BadFormat_RaisesAsPython(string format, string argument, string typeName, string message)
    {
        object[] arguments = argument.Length == 0 ? [] : [Argument(argument)];

        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonPercentFormat.Format(format, arguments));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    private static object Argument(string text) => text.StartsWith("D:", StringComparison.Ordinal) ? PythonDecimal.Parse(text[2..]) : text;
}
