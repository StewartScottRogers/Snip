namespace Snip.Eza.Metadata.UnitTests;

[TestClass]
public sealed class TimeStyleTests
{
    [TestMethod]
    [DataRow("default", TimeStyleKind.Default)]
    [DataRow("iso", TimeStyleKind.Iso)]
    [DataRow("long-iso", TimeStyleKind.LongIso)]
    [DataRow("full-iso", TimeStyleKind.FullIso)]
    [DataRow("relative", TimeStyleKind.Relative)]
    [DataRow("+%Y", TimeStyleKind.Custom)]
    public void TryParse_AcceptedValue_GivesItsKind(string text, TimeStyleKind expected)
    {
        bool parsed = TimeStyle.TryParse(text, out TimeStyle? style);

        Assert.IsTrue(parsed);
        Assert.AreEqual(expected, style!.Kind);
    }

    [TestMethod]
    [DataRow("+")]
    [DataRow("bogus")]
    [DataRow("")]
    [DataRow("ISO")]
    public void TryParse_RejectedValue_IsFalse(string text)
    {
        bool parsed = TimeStyle.TryParse(text, out TimeStyle? style);

        Assert.IsFalse(parsed);
        Assert.IsNull(style);
    }

    [TestMethod]
    public void TryParse_CustomWithNewline_SplitsOtherYearThenThisYear()
    {
        Assert.IsTrue(TimeStyle.TryParse("+%Y-old\n%m-%d-new", out TimeStyle? style));

        Assert.AreEqual("%Y-old", style.OtherYearFormat.Pattern);
        Assert.AreEqual("%m-%d-new", style.ThisYearFormat.Pattern);
    }

    [TestMethod]
    public void TryParse_CustomWithoutNewline_UsesOneFormatForBoth()
    {
        Assert.IsTrue(TimeStyle.TryParse("+%F", out TimeStyle? style));

        Assert.AreEqual("%F", style.OtherYearFormat.Pattern);
        Assert.AreEqual("%F", style.ThisYearFormat.Pattern);
    }
}
