using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Values;

/// <summary>
/// Pins agate 1.14.2's <c>Boolean.cast</c> (<c>boolean.py</c>, lines 32-60)
/// and <c>DataType.test</c> (<c>base.py</c>, lines 17-29).
/// </summary>
[TestClass]
public sealed class AgateBooleanTests
{
    /// <summary>Line 49 removes commas and strips; lines 51-58 look up the lower case in true then false values.</summary>
    [TestMethod]
    [DataRow("Yes", true)]
    [DataRow(" T ", true)]
    [DataRow("1", true)]
    [DataRow("1,", true)]
    [DataRow("y", true)]
    [DataRow("TRUE", true)]
    [DataRow("0", false)]
    [DataRow("No", false)]
    [DataRow("f", false)]
    [DataRow(",false,", false)]
    public void Cast_TrueOrFalseValue_CastsToBool(string value, bool expected)
    {
        Assert.AreEqual(expected, new AgateBoolean().Cast(value));
    }

    /// <summary>Line 60: <c>'Can not convert value %s to bool.' % d</c>, with <c>d</c> after line 49.</summary>
    [TestMethod]
    [DataRow("maybe", "Can not convert value maybe to bool.")]
    [DataRow(" 1,0 ", "Can not convert value 10 to bool.")]
    [DataRow("2", "Can not convert value 2 to bool.")]
    public void Cast_OtherText_RaisesCastError(string value, string message)
    {
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateBoolean().Cast(value));

        Assert.AreEqual(message, error.Message);
        Assert.AreEqual("CastError", ((PythonException)error).TypeName);
    }

    [TestMethod]
    public void Cast_None_IsNone()
    {
        Assert.IsNull(new AgateBoolean().Cast(null));
    }

    /// <summary>True and false values are compared with the lowered value but are not lowered themselves (lines 31-32).</summary>
    [TestMethod]
    public void Cast_CustomValues_AreNotLowered()
    {
        AgateBoolean upper = new(trueValues: ["Oui"], falseValues: ["Non"]);
        AgateBoolean lower = new(trueValues: ["oui"], falseValues: ["non"]);

        Assert.ThrowsExactly<AgateCastException>(() => upper.Cast("Oui"));
        Assert.AreEqual(true, lower.Cast("OUI"));
        Assert.AreEqual(false, lower.Cast("Non"));
        CollectionAssert.AreEqual(new[] { "Oui" }, upper.TrueValues.ToArray());
        CollectionAssert.AreEqual(new[] { "no", "n", "false", "f", "0" }, new AgateBoolean().FalseValues.ToArray());
        CollectionAssert.AreEqual(new[] { "yes", "y", "true", "t", "1" }, AgateBoolean.DefaultTrueValues.ToArray());
    }

    /// <summary><c>DataType.test</c> is false only on a <c>CastError</c>.</summary>
    [TestMethod]
    public void Test_Values_AreFalseOnlyOnCastError()
    {
        Assert.IsTrue(new AgateBoolean().Test("yes"));
        Assert.IsTrue(new AgateBoolean().Test(null));
        Assert.IsFalse(new AgateBoolean().Test("maybe"));
    }
}
