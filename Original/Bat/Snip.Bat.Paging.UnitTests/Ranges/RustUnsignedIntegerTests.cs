using Snip.Bat.Paging.Ranges;

namespace Snip.Bat.Paging.Tests.Ranges;

/// <summary>Pins RustUnsignedInteger to Rust's usize parsing as bat 0.27.0 reports it.</summary>
[TestClass]
public sealed class RustUnsignedIntegerTests
{
    [TestMethod]
    [DataRow("42", 42UL)]
    [DataRow("+7", 7UL)]
    [DataRow("007", 7UL)]
    [DataRow("18446744073709551615", ulong.MaxValue)]
    public void TryParse_Digits_GivesTheNumber(string text, ulong expected)
    {
        bool parses = RustUnsignedInteger.TryParse(text, out ulong value, out string? error);

        Assert.IsTrue(parses);
        Assert.AreEqual(expected, value);
        Assert.IsNull(error);
    }

    [TestMethod]
    [DataRow("", "cannot parse integer from empty string")]
    [DataRow("+", "invalid digit found in string")]
    [DataRow("-1", "invalid digit found in string")]
    [DataRow(" 3", "invalid digit found in string")]
    [DataRow("1x", "invalid digit found in string")]
    [DataRow("\u0661", "invalid digit found in string")]
    [DataRow("18446744073709551616", "number too large to fit in target type")]
    [DataRow("184467440737095516150", "number too large to fit in target type")]
    public void TryParse_NotAUsize_GivesRustsMessage(string text, string expected)
    {
        bool parses = RustUnsignedInteger.TryParse(text, out ulong value, out string? error);

        Assert.IsFalse(parses);
        Assert.AreEqual(0UL, value);
        Assert.AreEqual(expected, error);
    }
}
