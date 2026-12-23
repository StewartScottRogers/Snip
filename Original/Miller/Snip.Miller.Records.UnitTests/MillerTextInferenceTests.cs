namespace Snip.Miller.Records;

/// <summary>
/// Each answer was measured from mlr 6.24.0 with
/// <c>mlr --icsv --ojson put -q 'print "[" . $x . "] " . typeof($x)'</c> on a one-column CSV.
/// </summary>
[TestClass]
public sealed class MillerTextInferenceTests
{
    [TestMethod]
    [DataRow("1", 1L)]
    [DataRow("-1", -1L)]
    [DataRow("+1", 1L)]
    [DataRow("0", 0L)]
    [DataRow("-0", 0L)]
    [DataRow("0x1F", 31L)]
    [DataRow("0X1F", 31L)]
    [DataRow("0xff", 255L)]
    [DataRow("-0x10", -16L)]
    [DataRow("+0x10", 16L)]
    [DataRow("-0x0", 0L)]
    [DataRow("0x00000000000000001", 1L)]
    [DataRow("0xffffffffffffffff", -1L)]
    [DataRow("-0xffffffffffffffff", 1L)]
    [DataRow("-0x8000000000000000", long.MinValue)]
    [DataRow("-0x8000000000000001", long.MaxValue)]
    [DataRow("0b101", 5L)]
    [DataRow("0B11", 3L)]
    [DataRow("-0b11", -3L)]
    [DataRow("0b111111111111111111111111111111111111111111111111111111111111111", long.MaxValue)]
    [DataRow("0o17", 15L)]
    [DataRow("0O17", 15L)]
    [DataRow("0o777777777777777777777", long.MaxValue)]
    [DataRow("9223372036854775807", long.MaxValue)]
    [DataRow("-9223372036854775808", long.MinValue)]
    public void Infer_IntForm_IsIntWithItsValue(string text, long expected)
    {
        MillerValue value = MillerTextInference.Infer(text, leadingZeroIsOctal: false);

        Assert.AreEqual(MillerValueKind.Int, value.Kind);
        Assert.AreEqual(expected, value.IntValue);
        Assert.AreEqual(text, value.OutputText);
    }

    [TestMethod]
    [DataRow("1.5", 1.5)]
    [DataRow(".5", 0.5)]
    [DataRow("+.5", 0.5)]
    [DataRow("5.", 5.0)]
    [DataRow("1e3", 1000.0)]
    [DataRow("1E5", 100000.0)]
    [DataRow("1E-3", 0.001)]
    [DataRow("1e+05", 100000.0)]
    [DataRow("1.e5", 100000.0)]
    [DataRow("-1.5e+2", -150.0)]
    [DataRow("-.5e1", -5.0)]
    [DataRow("1.5E3", 1500.0)]
    [DataRow("00.5", 0.5)]
    [DataRow("01.5", 1.5)]
    [DataRow("007e1", 70.0)]
    [DataRow("0e0", 0.0)]
    [DataRow("-0.0", -0.0)]
    [DataRow("1e-400", 0.0)]
    [DataRow("9223372036854775808", 9223372036854775808.0)]
    [DataRow("-9223372036854775809", -9223372036854775809.0)]
    [DataRow("123456789012345678901234567890", 123456789012345678901234567890.0)]
    public void Infer_FloatForm_IsFloatWithItsValue(string text, double expected)
    {
        MillerValue value = MillerTextInference.Infer(text, leadingZeroIsOctal: false);

        Assert.AreEqual(MillerValueKind.Float, value.Kind);
        Assert.AreEqual(expected, value.FloatValue);
        Assert.AreEqual(text, value.OutputText);
    }

    [TestMethod]
    [DataRow("abc")]
    [DataRow("017")]
    [DataRow("007")]
    [DataRow("-007")]
    [DataRow("00")]
    [DataRow("-01")]
    [DataRow("+01")]
    [DataRow("08")]
    [DataRow("1_000")]
    [DataRow("Inf")]
    [DataRow("-Inf")]
    [DataRow("NaN")]
    [DataRow("infinity")]
    [DataRow("true")]
    [DataRow("1.2.3")]
    [DataRow("0x")]
    [DataRow("0b")]
    [DataRow("0b2")]
    [DataRow("0o8")]
    [DataRow("0z1")]
    [DataRow(" 1")]
    [DataRow("1 ")]
    [DataRow("1e")]
    [DataRow("1e+")]
    [DataRow("1x")]
    [DataRow("0xF.8")]
    [DataRow("0x1p3")]
    [DataRow("0x10000000000000000")]
    [DataRow("0b1111111111111111111111111111111111111111111111111111111111111111")]
    [DataRow("-0b1000000000000000000000000000000000000000000000000000000000000000")]
    [DataRow("0o1000000000000000000000")]
    [DataRow("1e400")]
    [DataRow("-1e400")]
    [DataRow(".")]
    [DataRow("-")]
    [DataRow("+")]
    [DataRow("e5")]
    [DataRow("1d")]
    public void Infer_NonNumber_IsString(string text)
    {
        MillerValue value = MillerTextInference.Infer(text, leadingZeroIsOctal: false);

        Assert.AreEqual(MillerValueKind.String, value.Kind);
        Assert.AreEqual(text, value.OutputText);
    }

    [TestMethod]
    public void Infer_EmptyText_IsEmpty()
    {
        MillerValue value = MillerTextInference.Infer(string.Empty, leadingZeroIsOctal: false);

        Assert.AreSame(MillerValue.Empty, value);
    }

    /// <summary>Measured with <c>mlr -O</c>: a leading-zero int is octal, or decimal when it has an 8 or 9.</summary>
    [TestMethod]
    [DataRow("017", 15L)]
    [DataRow("007", 7L)]
    [DataRow("-007", -7L)]
    [DataRow("+01", 1L)]
    [DataRow("00", 0L)]
    [DataRow("08", 8L)]
    [DataRow("0777777777777777777777", long.MaxValue)]
    [DataRow("-01000000000000000000000", long.MinValue)]
    [DataRow("0o17", 15L)]
    [DataRow("1", 1L)]
    public void Infer_LeadingZeroIsOctal_IsOctalOrDecimalInt(string text, long expected)
    {
        MillerValue value = MillerTextInference.Infer(text, leadingZeroIsOctal: true);

        Assert.AreEqual(MillerValueKind.Int, value.Kind);
        Assert.AreEqual(expected, value.IntValue);
        Assert.AreEqual(text, value.OutputText);
    }

    [TestMethod]
    [DataRow("01000000000000000000000", DisplayName = "one more than the largest int")]
    [DataRow("-01000000000000000000001", DisplayName = "one less than the smallest int")]
    [DataRow("0777777777777777777777777777777777", DisplayName = "many digits")]
    public void Infer_LeadingZeroIsOctalTooBigForAnInt_IsString(string text)
    {
        MillerValue value = MillerTextInference.Infer(text, leadingZeroIsOctal: true);

        Assert.AreEqual((MillerValueKind.String, text), (value.Kind, value.OutputText));
    }

    [TestMethod]
    public void Infer_LeadingZeroIsOctalAndFloat_IsFloat()
    {
        MillerValue value = MillerTextInference.Infer("01.5", leadingZeroIsOctal: true);

        Assert.AreEqual(MillerValueKind.Float, value.Kind);
        Assert.AreEqual(1.5, value.FloatValue);
    }
}
