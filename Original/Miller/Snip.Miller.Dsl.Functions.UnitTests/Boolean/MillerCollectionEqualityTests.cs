using static Snip.Miller.Dsl.Functions.BooleanFunctions.BooleanTestValues;

namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print a == b}'</c> on mlr 6.24.0.</summary>
[TestClass]
public sealed class MillerCollectionEqualityTests
{
    [TestMethod]
    public void AreEqual_Maps_GiveMillersAnswer()
    {
        Assert.IsTrue(MillerCollectionEquality.AreEqual(Map(("a", Int(1)), ("b", Int(2))), Map(("b", Int(2)), ("a", Int(1)))));
        Assert.IsTrue(MillerCollectionEquality.AreEqual(Map(("a", Array(Int(1)))), Map(("a", Array(Int(2))))));
        Assert.IsTrue(MillerCollectionEquality.AreEqual(Map(("a", Map(("x", Int(1))))), Map(("a", Map(("y", Int(2)))))));
        Assert.IsTrue(MillerCollectionEquality.AreEqual(Map(("a", Int(1))), Map(("a", MillerValue.FromFloat(1.0)))));
        Assert.IsTrue(MillerCollectionEquality.AreEqual(Map(("a", MillerValue.Error)), Map(("a", MillerValue.Error))));
        Assert.IsTrue(MillerCollectionEquality.AreEqual(Map(("a", MillerValue.True)), Map(("a", MillerValue.True))));
        Assert.IsTrue(MillerCollectionEquality.AreEqual(Map(("a", MillerValue.Empty)), Map(("a", MillerValue.Empty))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Map(("a", Int(1))), Map(("a", MillerValue.FromString("1")))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Map(("a", MillerValue.FromString("x"))), Map(("a", MillerValue.FromString("y")))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Map(("a", MillerValue.True)), Map(("a", Int(1)))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Map(("a", MillerValue.True)), Map(("a", MillerValue.False))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Map(("a", Int(1)), ("b", Int(2))), Map(("a", Int(1)))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Map(("a", Int(1))), Map(("b", Int(1)))));
    }

    [TestMethod]
    public void AreEqual_Arrays_GiveMillersAnswer()
    {
        Assert.IsTrue(MillerCollectionEquality.AreEqual(Array(Int(1), MillerValue.FromString("a")), Array(Int(1), MillerValue.FromString("a"))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(Int(1)), Array(Int(1), Int(2))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(Int(1), MillerValue.Absent), Array(Int(1), MillerValue.Absent)));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(Map(("a", Int(1)))), Array(Map(("a", Int(2))))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(Array(Int(1))), Array(Array(Int(2)))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(MillerValue.True), Array(Int(1))));
    }

    [TestMethod]
    public void AreEqual_ArraysHoldingErrors_AreUnequalWhereMillerStops()
    {
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(MillerValue.Error), Array(MillerValue.Error)));
    }

    [TestMethod]
    public void AreEqual_ArraysAndMapsHoldingBytes_ComparesTheBytes()
    {
        MillerValue hi = MillerValue.FromBytes("hi"u8.ToArray());

        Assert.IsTrue(MillerCollectionEquality.AreEqual(Array(hi), Array(MillerValue.FromBytes("hi"u8.ToArray()))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(hi), Array(MillerValue.FromBytes("ho"u8.ToArray()))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(hi), Array(MillerValue.FromString("6869"))));
        Assert.IsTrue(MillerCollectionEquality.AreEqual(Map(("a", hi)), Map(("a", MillerValue.FromBytes("hi"u8.ToArray())))));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Map(("a", hi)), Map(("a", MillerValue.FromBytes("ho"u8.ToArray())))));
    }
}
