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
    public void AreEqual_ArrayElementsWhoseComparisonIsAnError_StopsAsMillerDoes()
    {
        MillerValue funct = MillerValue.FromFunction(new object(), "f");

        MillerArrayComparisonException stopped = Assert.ThrowsExactly<MillerArrayComparisonException>(
            () => MillerCollectionEquality.AreEqual(Array(MillerValue.Error), Array(MillerValue.Error)));
        Assert.AreEqual("Internal coding error detected at file cmp.go line 252", stopped.Message);
        Assert.ThrowsExactly<MillerArrayComparisonException>(() => MillerCollectionEquality.AreEqual(Array(funct), Array(Int(1))));
        Assert.ThrowsExactly<MillerArrayComparisonException>(() => MillerCollectionEquality.AreEqual(Array(Array(funct), Int(2)), Array(Array(Int(1)), Int(3))));
    }

    /// <summary>Measured: <c>[1, f] == [2, f]</c>, <c>[f, 1] == [f]</c> and <c>[[1], f] == [[2], f]</c> are false, and two maps never compare functs.</summary>
    [TestMethod]
    public void AreEqual_DifferenceBeforeAFunct_IsUnequalWithoutReachingIt()
    {
        MillerValue funct = MillerValue.FromFunction(new object(), "f");

        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(Int(1), funct), Array(Int(2), funct)));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(funct, Int(1)), Array(funct)));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(Array(Int(1)), funct), Array(Array(Int(2)), funct)));
        Assert.IsFalse(MillerCollectionEquality.AreEqual(Array(Array(Int(1)), funct), Array(Array(), funct)));
        Assert.IsTrue(MillerCollectionEquality.AreEqual(Map(("a", funct)), Map(("a", funct))));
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
