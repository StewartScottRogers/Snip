using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Inference;

/// <summary>Pins agate 1.14.2's <c>TimeDelta.cast</c> (<c>agate/data_types/time_delta.py</c>, lines 13-40).</summary>
[TestClass]
public sealed class AgateTimeDeltaTests
{
    /// <summary>
    /// Lines 32-40: <c>pytimeparse.parse</c>'s seconds become <c>timedelta(seconds=seconds)</c>, shown as
    /// <c>str()</c> shows it.
    /// </summary>
    [TestMethod]
    [DataRow("1:24", "0:01:24")]
    [DataRow(" 4 days 5 hours ", "4 days, 5:00:00")]
    [DataRow("1:24:30", "1:24:30")]
    [DataRow("1.5s", "0:00:01.500000")]
    [DataRow("-1s", "-1 day, 23:59:59")]
    public void Cast_TimeExpression_GivesTheTimeDelta(string value, string expected)
    {
        Assert.AreEqual(expected, new AgateTimeDelta().Cast(value)!.ToString());
    }

    /// <summary>Lines 22-27: None, and a stripped value whose lower case is a default null value, are None.</summary>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("NA")]
    [DataRow("n/a")]
    [DataRow("NONE")]
    [DataRow("null")]
    [DataRow(" . ")]
    public void Cast_NullValue_IsNone(string? value)
    {
        Assert.IsNull(new AgateTimeDelta().Cast(value));
    }

    /// <summary>Lines 37-38: no time format matches: <c>Can not parse value "%s" to as timedelta.</c></summary>
    [TestMethod]
    [DataRow("abc")]
    [DataRow("007")]
    public void Cast_NotATimeExpression_CanNotParse(string value)
    {
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateTimeDelta().Cast(value));

        Assert.AreEqual($"Can not parse value \"{value}\" to as timedelta.", error.Message);
    }

    /// <summary>The null values given replace the defaults.</summary>
    [TestMethod]
    public void Cast_GivenNullValues_ReplaceTheDefaults()
    {
        AgateTimeDelta timeDelta = new(["-"]);

        Assert.IsNull(timeDelta.Cast("-"));
        Assert.ThrowsExactly<AgateCastException>(() => timeDelta.Cast("NA"));
    }
}
