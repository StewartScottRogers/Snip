using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Values;

/// <summary>Pins agate 1.14.2's <c>Text.cast</c> (<c>text.py</c>, lines 17-32).</summary>
[TestClass]
public sealed class AgateTextTests
{
    /// <summary>Line 29: with <c>cast_nulls</c>, <c>d.strip().lower() in self.null_values</c> is <c>None</c>; otherwise <c>str(d)</c>.</summary>
    [TestMethod]
    public void Cast_CastNullsOn_NullValueIsNone()
    {
        AgateText text = new();

        Assert.IsTrue(text.CastNulls);
        Assert.IsNull(text.Cast(" NA "));
        Assert.IsNull(text.Cast(null));
        Assert.AreEqual("  a ", text.Cast("  a "));
        Assert.IsTrue(text.Test("anything"));
    }

    [TestMethod]
    public void Cast_CastNullsOff_KeepsNullValues()
    {
        AgateText text = new(castNulls: false);

        Assert.IsFalse(text.CastNulls);
        Assert.AreEqual("NA", text.Cast("NA"));
        Assert.AreEqual(string.Empty, text.Cast(string.Empty));
        Assert.IsNull(text.Cast(null));
    }
}
