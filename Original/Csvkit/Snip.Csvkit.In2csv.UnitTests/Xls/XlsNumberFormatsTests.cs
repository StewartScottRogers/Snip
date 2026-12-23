using Snip.Csvkit.In2csv.Xls;

namespace Snip.Csvkit.In2csv.UnitTests.Xls;

/// <summary><see cref="XlsNumberFormats"/>: xlrd 2.0.2's <c>is_date_format_string</c> and <c>std_format_code_types</c>, as in2csv's output showed them.</summary>
[TestClass]
public sealed class XlsNumberFormatsTests
{
    [TestMethod]
    [DataRow("d", true)]
    [DataRow("yyyy\\-mm\\-dd\\ hh:mm", true)]
    [DataRow("[Red]h\\0", true)]
    [DataRow("[h]:mm:ss;@", true)]
    [DataRow("[unclosed d", true)]
    [DataRow("[$-409]d*0_0", true)]
    [DataRow("0.00", false)]
    [DataRow("\"day\"0", false)]
    [DataRow("\"unclosed d", false)]
    [DataRow("0000d", false)]
    [DataRow("0.00E+00", false)]
    [DataRow("General", false)]
    [DataRow("", false)]
    [DataRow("d\\", true)]
    public void IsDate_AFormatString_CountsItsLettersAndDigits(string format, bool expected) => Assert.AreEqual(expected, XlsNumberFormats.IsDate(format));

    [TestMethod]
    [DataRow(0, false)]
    [DataRow(14, true)]
    [DataRow(22, true)]
    [DataRow(47, true)]
    [DataRow(49, false)]
    [DataRow(58, true)]
    [DataRow(60, false)]
    [DataRow(71, true)]
    public void Standard_ACode_SaysWhetherItIsADate(int code, bool expected) => Assert.AreEqual(expected, XlsNumberFormats.Standard[code]);

    [TestMethod]
    public void Standard_ACodeBetweenTheRanges_IsNotThere() => Assert.IsFalse(XlsNumberFormats.Standard.ContainsKey(23));
}
