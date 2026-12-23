namespace Snip.Eza.Code.Rendering;

/// <summary>Pins <see cref="CodeNumbers"/> to eza 0.23.5's text.</summary>
[TestClass]
public sealed class CodeNumbersTests
{
    [TestMethod]
    [DataRow(true, "12,000,000")]
    [DataRow(false, "12000000")]
    public void Count_Thousands_AreGroupedWhenAsked(bool groupsDigits, string expected) =>
        Assert.AreEqual(expected, new CodeNumbers(groupsDigits).Count(12_000_000));

    [TestMethod]
    [DataRow(1, 16, "6.2%")]
    [DataRow(3, 16, "18.8%")]
    [DataRow(23, 80, "28.8%")]
    [DataRow(109, 400, "27.2%")]
    [DataRow(0, 1234, "0.0%")]
    [DataRow(4, 4, "100.0%")]
    [DataRow(0, 0, null)]
    public void Percent_Share_HasOneDecimalWithTiesToEven(long code, long total, string? expected) =>
        Assert.AreEqual(expected, CodeNumbers.Percent(code, total));
}
