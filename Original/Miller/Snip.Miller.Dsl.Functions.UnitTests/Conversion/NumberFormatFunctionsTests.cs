namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>Miller's <c>fmtnum</c> and <c>fmtifnum</c>. Every expected value was measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...); print ...}'</c>.</summary>
[TestClass]
public sealed class NumberFormatFunctionsTests
{
    [TestMethod]
    [DataRow("17|s:%d", "int 17")]
    [DataRow("3.1|s:%d", "int 3")]
    [DataRow("3.9|s:%d", "int 3")]
    [DataRow("-3.9|s:%d", "int -3")]
    [DataRow("3.9|s:%x", "int 3")]
    [DataRow("Infinity|s:%d", "int -9223372036854775808")]
    [DataRow("17|s:%x", "int 11")]
    [DataRow("-17|s:%x", "int -11")]
    [DataRow("17|s:%X", "int 11")]
    [DataRow("255|s:%X", "string FF")]
    [DataRow("17|s:%08llx", "int 00000011")]
    [DataRow("17|s:%#x", "int 0x11")]
    [DataRow("255|s:%#X", "int 0XFF")]
    [DataRow("17|s:%#o", "int 021")]
    [DataRow("0|s:%#o", "int 0")]
    [DataRow("17|s:%o", "int 21")]
    [DataRow("17|s:%O", "int 0o21")]
    [DataRow("17|s:%b", "int 10001")]
    [DataRow("17|s:%#b", "int 0b10001")]
    [DataRow("17|s:%#08x", "int 0x00000011")]
    [DataRow("17|s:%5d", "string    17")]
    [DataRow("17|s:%-5d]", "string 17   ]")]
    [DataRow("17|s:%-08d]", "string 17      ]")]
    [DataRow("17|s:%0-5d]", "string 17   ]")]
    [DataRow("17|s:%+d", "int +17")]
    [DataRow("17|s:% d", "string  17")]
    [DataRow("17|s:%+x", "int +11")]
    [DataRow("17|s:% x", "string  11")]
    [DataRow("-17|s:%05d", "int -0017")]
    [DataRow("17|s:%.3d", "int 017")]
    [DataRow("17|s:%10.4x]", "string       0011]")]
    [DataRow("0|s:%.0d]", "string ]")]
    [DataRow("0|s:%3.0d]", "string    ]")]
    [DataRow("8|s:%02d", "string 08")]
    [DataRow("17|s:%i", "int 17")]
    [DataRow("17|s:%#d", "int 17")]
    [DataRow("-5|s:%0d", "int -5")]
    [DataRow("17|s:%-+d", "int +17")]
    [DataRow("17|s:%5.2.3d", "string %!.(int64=   17)3d")]
    [DataRow("17|s:%u", "int 17")]
    [DataRow("17|s:%lu", "int 17")]
    [DataRow("17|s:%ld", "int 17")]
    [DataRow("17|s:%lld", "int 17")]
    [DataRow("17|s:%D", "int 17")]
    [DataRow("17|s:%d items", "string 17 items")]
    [DataRow("17|s:[%d]", "string [17]")]
    [DataRow("d:0x10|s:%d", "int 16")]
    [DataRow("true|s:%d", "int 1")]
    [DataRow("false|s:%.2f", "float 0.00")]
    public void Evaluate_FmtnumWithIntVerb_GivesMillersValue(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("fmtnum", arguments));
    }

    [TestMethod]
    [DataRow("17|s:%08.3lf", "float 0017.000")]
    [DataRow("17|s:%lf", "float 17.000000")]
    [DataRow("17|s:%le", "float 1.700000e+01")]
    [DataRow("17|s:%lg", "float 17")]
    [DataRow("3.123456789|s:%f", "float 3.123457")]
    [DataRow("3.123456789|s:%.2f", "float 3.12")]
    [DataRow("3.125|s:%.2f", "float 3.12")]
    [DataRow("2.5|s:%.0f", "float 2")]
    [DataRow("3.5|s:%.0f", "float 4")]
    [DataRow("0.5|s:%.0f", "float 0")]
    [DataRow("0.006|s:%.2f", "float 0.01")]
    [DataRow("0.0004|s:%.2f", "float 0.00")]
    [DataRow("9.99|s:%.1f", "float 10.0")]
    [DataRow("-3.1|s:%08.2f", "float -0003.10")]
    [DataRow("3.1|s:%+.2f", "float +3.10")]
    [DataRow("3.1|s:% .2f", "string  3.10")]
    [DataRow("3.1|s:%-8.2f]", "string 3.10    ]")]
    [DataRow("17|s:%+08.2f", "float +0017.00")]
    [DataRow("1.5|s:%5.2.3f", "string %!.(float64=  1.5)3f")]
    [DataRow("3.1|s:%F", "float 3.100000")]
    [DataRow("12345.678|s:%e", "float 1.234568e+04")]
    [DataRow("12345.678|s:%.2E", "float 1.23E+04")]
    [DataRow("0.000012345|s:%e", "float 1.234500e-05")]
    [DataRow("1e100|s:%e", "float 1.000000e+100")]
    [DataRow("17|s:%08.3le", "float 1.700e+01")]
    [DataRow("17|s:%.0e", "float 2e+01")]
    [DataRow("0|s:%e", "float 0.000000e+00")]
    [DataRow("12345.678|s:%g", "float 12345.678")]
    [DataRow("12345.678|s:%.3g", "float 1.23e+04")]
    [DataRow("0.0001|s:%g", "float 0.0001")]
    [DataRow("0.00001|s:%g", "float 1e-05")]
    [DataRow("1e21|s:%g", "float 1e+21")]
    [DataRow("123456789.0|s:%g", "float 1.23456789e+08")]
    [DataRow("100000|s:%g", "float 100000")]
    [DataRow("1000000.0|s:%g", "float 1e+06")]
    [DataRow("1e6|s:%G", "float 1E+06")]
    [DataRow("1.5|s:%.10g", "float 1.5")]
    [DataRow("100|s:%.2g", "float 1e+02")]
    [DataRow("17|s:%.0g", "float 2e+01")]
    [DataRow("0|s:%g", "float 0")]
    [DataRow("5e-324|s:%g", "float 5e-324")]
    [DataRow("0.1|s:%.20f", "float 0.10000000000000000555")]
    [DataRow("-0.0|s:%f", "float -0.000000")]
    [DataRow("17|s:%#.3g", "float 17.0")]
    [DataRow("17.0|s:%#g", "float 17.0000")]
    [DataRow("0.0|s:%#g", "float 0.00000")]
    [DataRow("17|s:%#e", "float 1.700000e+01")]
    [DataRow("17|s:%#.0e", "float 2.e+01")]
    [DataRow("17|s:%#f", "float 17.000000")]
    [DataRow("Infinity|s:%f", "float +Inf")]
    [DataRow("-Infinity|s:%08.2f", "string     -Inf")]
    [DataRow("Infinity|s:% f", "string  Inf")]
    [DataRow("NaN|s:%f", "float NaN")]
    [DataRow("NaN|s:%+f", "string +NaN")]
    [DataRow("NaN|s:% f", "string  NaN")]
    public void Evaluate_FmtnumWithFloatVerb_GivesMillersValue(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("fmtnum", arguments));
    }

    [TestMethod]
    [DataRow("1234567|s:%_d", "string 1,234,567")]
    [DataRow("123|s:%_d", "int 123")]
    [DataRow("-1234567|s:%+_d", "string -1,234,567")]
    [DataRow("1234567|s:%+_d", "string +1,234,567")]
    [DataRow("1234567|s:%_lld", "string 1,234,567")]
    [DataRow("1234567.891|s:%_d", "string 1,234,567")]
    [DataRow("1234567|s:%12_d]", "string    1,234,567]")]
    [DataRow("1234567|s:%012_d]", "string 000,001,234,567]")]
    [DataRow("-1234567.891|s:%_f", "string -1,234,567.891000")]
    [DataRow("1234567.5|s:%.2_f", "string 1,234,567.50")]
    [DataRow("1234567.5|s:%-14_f]", "string 1,234,567.500000]")]
    [DataRow("1234567.5|s:%013_f]", "string 1,234,567.500000]")]
    [DataRow("1234567.4|s:%.0_f", "string 1,234,567")]
    [DataRow("1234567|s:%_f", "string 1,234,567.000000")]
    [DataRow("1234567|s:%_x", "string %!_(string=1234567)x")]
    [DataRow("17|s:%_e", "string %!_(string=17)e")]
    [DataRow("1234567|s:%'d", "string %!'(string=1234567)d")]
    public void Evaluate_FmtnumWithSeparatedVerb_GroupsThousands(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("fmtnum", arguments));
    }

    [TestMethod]
    [DataRow("17|s:%s", "string 17")]
    [DataRow("17|s:%5s", "string    17")]
    [DataRow("17|s:%-5sX", "string 17   X")]
    [DataRow("17|s:%05s", "string 00017")]
    [DataRow("17|s:%+s", "string 17")]
    [DataRow("17|s:%#s", "string 17")]
    [DataRow("17|s:%5.1s", "string     1")]
    [DataRow("17|s:%v", "string 17")]
    [DataRow("17|s:%-5v]", "string 17   ]")]
    [DataRow("17|s:%#v", "string \"17\"")]
    [DataRow("17|s:%q", "string \"17\"")]
    [DataRow("17|s:%10q]", "string       \"17\"]")]
    [DataRow("17|s:%.1q", "string \"1\"")]
    [DataRow("17|s:%5.1q", "string   \"1\"")]
    [DataRow("17|s:%+q", "string \"17\"")]
    [DataRow("17|s:%#q", "string `17`")]
    [DataRow("17|s:%c", "string %!c(string=17)")]
    [DataRow("17|s:%t", "string %!t(string=17)")]
    [DataRow("17|s:%_s", "string %!_(string=17)s")]
    [DataRow("17|s:%l", "string %!l(string=17)")]
    [DataRow("17|s:%lq", "string %!l(string=17)q")]
    [DataRow("17|s:%lls", "string %!l(string=17)ls")]
    [DataRow("17|s:%ü", "string %!ü(string=17)")]
    [DataRow("17|s:%", "string %!(NOVERB)%!(EXTRA string=17)")]
    [DataRow("17|s:%5", "string %!(NOVERB)%!(EXTRA string=17)")]
    [DataRow("17|s:%5.2", "string %!(NOVERB)%!(EXTRA string=17)")]
    [DataRow("17|s:%.", "string %!.(string=17)")]
    [DataRow("17|s:%99999999999d", "string %!(NOVERB)%!(EXTRA int64=17)")]
    [DataRow("2.5|s:%99999999999d", "string %!(NOVERB)%!(EXTRA int=2)")]
    [DataRow("2.5|s:%.99999999999lf", "string %!(NOVERB)%!(EXTRA float64=2.5)")]
    [DataRow("2.5|s:%1.2.3d", "string %!.(int=02)3d")]
    [DataRow("17|s:%5.", "string %!.(string=   17)")]
    [DataRow("17|s:%-5.", "string %!.(string=17   )")]
    [DataRow("17|s:%05.", "string %!.(string=00017)")]
    [DataRow("1.5|s:%s", "string 1.5")]
    [DataRow("true|s:%s", "string 1")]
    public void Evaluate_FmtnumWithStringVerb_FormatsTheNumbersText(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("fmtnum", arguments));
    }

    [TestMethod]
    [DataRow("17|s:abc", "error (error)")]
    [DataRow("17|s:%d%d", "error (error)")]
    [DataRow("17|empty", "error (error)")]
    [DataRow("17|3", "error (error)")]
    [DataRow("s:abc|s:%d", "error (error)")]
    [DataRow("empty|s:%d", "error (error)")]
    [DataRow("error|s:%d", "error (error)")]
    [DataRow("17|absent", "absent ")]
    [DataRow("s:abc|absent", "absent ")]
    [DataRow("empty|absent", "absent ")]
    [DataRow("error|absent", "error (error)")]
    [DataRow("absent|s:%d", "absent ")]
    [DataRow("absent|17", "absent ")]
    [DataRow("absent|1.5", "absent ")]
    [DataRow("absent|empty", "absent ")]
    [DataRow("absent|absent", "absent ")]
    [DataRow("absent|true", "error (error)")]
    [DataRow("absent|map", "error (error)")]
    [DataRow("17|true", "error (error)")]
    public void Evaluate_FmtnumWithTypeMismatch_GivesMillersDisposition(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("fmtnum", arguments));
    }

    [TestMethod]
    [DataRow("s:abc|s:%d", "string abc")]
    [DataRow("3|s:%.2f", "float 3.00")]
    [DataRow("3|s:abc", "int 3")]
    [DataRow("empty|s:%d", "empty ")]
    [DataRow("absent|s:%d", "absent ")]
    public void Evaluate_Fmtifnum_GivesTheInputWhereFmtnumErrs(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("fmtifnum", arguments));
    }

    [TestMethod]
    [DataRow("fmtnum", "abc", "error (error)", "mlr: unhandled format string \"abc\": no leading \"%\"\n")]
    [DataRow("fmtifnum", "abc", "int 17", "mlr: unhandled format string \"abc\": no leading \"%\"\n")]
    [DataRow("fmtnum", "%d%d", "error (error)", "mlr: unhandled format string \"%d%d\": needs no \"%\" after the first\n")]
    [DataRow("fmtnum", "%%", "error (error)", "mlr: unhandled format string \"%%\": needs no \"%\" after the first\n")]
    [DataRow("fmtnum", "a\"b\t\\é", "error (error)", "mlr: unhandled format string \"a\"b\t\\é\": no leading \"%\"\n")]
    [DataRow("fmtnum", "%d", "int 17", "")]
    public void Call_UnhandledFormat_PrintsMillersLineOnEveryCall(string name, string format, string expected, string expectedLine)
    {
        using StringWriter output = new();

        string first = ConversionCalls.CallWritingTo(output, name, MillerValue.FromInt(17), ConversionCalls.S(format));
        string second = ConversionCalls.CallWritingTo(output, name, MillerValue.FromInt(17), ConversionCalls.S(format));

        Assert.AreEqual((expected, expected), (first, second));
        Assert.AreEqual(expectedLine + expectedLine, output.ToString());
    }

    [TestMethod]
    public void Call_UnhandledFormatOfArray_PrintsALineForEachNumber()
    {
        using StringWriter output = new();
        MillerValue array = ConversionCalls.Array(MillerValue.FromInt(1), MillerValue.True, ConversionCalls.S("x"));

        ConversionCalls.CallWritingTo(output, "fmtnum", array, ConversionCalls.S("abc"));

        Assert.AreEqual(string.Concat(Enumerable.Repeat("mlr: unhandled format string \"abc\": no leading \"%\"\n", 2)), output.ToString());
    }

    [TestMethod]
    public void Evaluate_FmtnumOfMap_FormatsEveryValue()
    {
        MillerValue map = ConversionCalls.Map(("a", MillerValue.FromFloat(3.1)), ("b", ConversionCalls.Array(MillerValue.FromInt(1), ConversionCalls.S("x"))));

        Assert.AreEqual("map {\n  \"a\": 3.100,\n  \"b\": [1.000, (error)]\n}", ConversionCalls.Call("fmtnum", map, ConversionCalls.S("%.3f")));
    }

    [TestMethod]
    public void Evaluate_FmtifnumOfMap_KeepsValuesThatAreNotNumbers()
    {
        MillerValue map = ConversionCalls.Map(("a", ConversionCalls.S("x")), ("b", ConversionCalls.Array(MillerValue.FromInt(2))));

        Assert.AreEqual("map {\n  \"a\": \"x\",\n  \"b\": [2.0]\n}", ConversionCalls.Call("fmtifnum", map, ConversionCalls.S("%.1f")));
    }
}
