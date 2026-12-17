using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.IsoDate;

namespace Snip.Csvkit.Agate.UnitTests.Types.IsoDate;

/// <summary>Pins CPython 3.14's <c>check_time_args</c> (<c>_datetimemodule.c</c> lines 674-692) below zero.</summary>
[TestClass]
public sealed class PythonDateTimeArgumentsTests
{
    /// <summary>A negative part is refused as one past the maximum is (line 677).</summary>
    [TestMethod]
    public void CheckTime_NegativeHour_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonDateTimeArguments.CheckTime(-1, 0, 0, 0));

        Assert.AreEqual("hour must be in 0..23, not -1", error.Message);
    }
}
