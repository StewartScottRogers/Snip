using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Values;

/// <summary>Pins CPython 3.14's <c>Lib/_pydatetime.py</c> <c>date.isoformat</c> and <c>date.__str__</c>.</summary>
[TestClass]
public sealed class PythonDateTests
{
    /// <summary><c>date.isoformat</c>: <c>"%04d-%02d-%02d"</c>; <c>date.__str__ = isoformat</c>.</summary>
    [TestMethod]
    public void IsoFormatAndToString_Date_PadYearMonthAndDay()
    {
        PythonDate date = new(new DateOnly(5, 1, 2));

        Assert.AreEqual("0005-01-02", date.IsoFormat());
        Assert.AreEqual("0005-01-02", date.ToString());
        Assert.AreEqual("2024-12-31", new PythonDate(new DateOnly(2024, 12, 31)).ToString());
    }
}
