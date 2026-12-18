using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Table;

/// <summary>CPython 3.14's <c>time.__str__</c> (<c>Lib/_pydatetime.py</c>, <c>time.isoformat</c>).</summary>
[TestClass]
public sealed class PythonTimeTests
{
    [TestMethod]
    [DataRow(1, 2, 3, 0, "01:02:03", DisplayName = "Whole seconds")]
    [DataRow(23, 59, 0, 500, "23:59:00.000500", DisplayName = "Microseconds")]
    public void ToString_Time_IsIsoFormat(int hour, int minute, int second, int microsecond, string expected)
    {
        Assert.AreEqual(expected, new PythonTime(hour, minute, second, microsecond).ToString());
    }
}
