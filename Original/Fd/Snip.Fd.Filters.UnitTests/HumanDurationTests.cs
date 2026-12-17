namespace Snip.Fd.Filters.UnitTests;

[TestClass]
public sealed class HumanDurationTests
{
    [TestMethod]
    [DataRow("2d", 2 * 86_400.0)]
    [DataRow("1 day", 86_400.0)]
    [DataRow("2days", 2 * 86_400.0)]
    [DataRow("1 d", 86_400.0)]
    [DataRow("1w 2d", 9 * 86_400.0)]
    [DataRow("1h30min", 5_400.0)]
    [DataRow("1d12h", 129_600.0)]
    [DataRow("5 minutes", 300.0)]
    [DataRow("1hr", 3_600.0)]
    [DataRow("1sec", 1.0)]
    [DataRow(" 10s ", 10.0)]
    [DataRow("1500ms", 1.5)]
    [DataRow("1y", 31_557_600.0)]
    [DataRow("1month", 2_630_016.0)]
    public void TryParse_ValidDuration_GivesItsLength(string text, double seconds)
    {
        Assert.IsTrue(HumanDuration.TryParse(text, out TimeSpan duration));
        Assert.AreEqual(TimeSpan.FromSeconds(seconds), duration);
    }

    [TestMethod]
    [DataRow("nope")]
    [DataRow("10")]
    [DataRow("3M")]
    [DataRow("1D")]
    [DataRow("")]
    [DataRow("99999999999999999999999999999999s")]
    [DataRow("999999999999y")]
    [DataRow("29000y 29000y")]
    public void TryParse_InvalidDuration_Fails(string text)
    {
        Assert.IsFalse(HumanDuration.TryParse(text, out TimeSpan duration));
        Assert.AreEqual(TimeSpan.Zero, duration);
    }
}
