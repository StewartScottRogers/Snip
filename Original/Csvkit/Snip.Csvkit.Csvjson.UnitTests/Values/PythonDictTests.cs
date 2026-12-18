using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.UnitTests.Values;

/// <summary>A Python <c>dict</c>'s key order and key equality.</summary>
[TestClass]
public sealed class PythonDictTests
{
    [TestMethod]
    public void Set_KeyAlreadyPresent_ReplacesTheValueInItsFirstPlace()
    {
        PythonDict dict = new();

        dict.Set("a", 1);
        dict.Set("b", 2);
        dict.Set("a", 3);

        CollectionAssert.AreEqual(new object?[] { "a", "b" }, dict.Keys.ToArray());
        Assert.AreEqual(3, dict.Get("a"));
    }

    [TestMethod]
    public void Set_NegativeZeroAfterZero_IsTheSameKey()
    {
        PythonDict dict = new();

        dict.Set(0.0, "zero");
        dict.Set(-0.0, "negative zero");

        Assert.AreEqual(1, dict.Count);
        Assert.AreEqual("negative zero", dict.Get(0.0));
    }

    [TestMethod]
    public void Set_TwoNaNs_AreTwoKeys()
    {
        PythonDict dict = new();

        dict.Set(double.NaN, 1);
        dict.Set(double.NaN, 2);

        Assert.AreEqual(2, dict.Count);
    }

    [TestMethod]
    public void Set_NoneAndZero_AreTwoKeys()
    {
        PythonDict noneFirst = new();
        PythonDict zeroFirst = new();

        noneFirst.Set(null, 1);
        noneFirst.Set(0.0, 2);
        zeroFirst.Set(0.0, 1);
        zeroFirst.Set(null, 2);

        Assert.AreEqual(2, noneFirst.Count);
        Assert.AreEqual(2, zeroFirst.Count);
    }

    [TestMethod]
    public void Set_NoneKey_IsFoundAgain()
    {
        PythonDict dict = new();

        dict.Set(null, 1);
        dict.Set(1.5, 2);

        Assert.IsTrue(dict.ContainsKey(null));
        Assert.AreEqual(1, dict.Get(null));
        Assert.AreEqual(2, dict.Get(1.5));
        Assert.IsFalse(dict.ContainsKey("1.5"));
        Assert.IsNull(dict.Get("missing"));
    }
}
