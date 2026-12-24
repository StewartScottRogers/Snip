namespace Snip.Miller.Records;

/// <summary>That the reasons of errors are kept only in the run that asks for them.</summary>
[TestClass]
public sealed class MillerErrorReasonsTests
{
    [TestMethod]
    public void AreKeptHere_OutsideARun_IsFalse() => Assert.IsFalse(MillerErrorReasons.AreKeptHere);

    [TestMethod]
    public void StartRun_InsideARunThatKeepsReasons_StartsWithoutAndGivesTheCallersSettingBack()
    {
        using (MillerErrorReasons outer = MillerErrorReasons.StartRun())
        {
            Assert.IsFalse(MillerErrorReasons.AreKeptHere);
            outer.AreKept = true;
            using (MillerErrorReasons inner = MillerErrorReasons.StartRun())
            {
                Assert.IsFalse(inner.AreKept);
                Assert.IsFalse(MillerErrorReasons.AreKeptHere);
            }

            Assert.IsTrue(MillerErrorReasons.AreKeptHere);
        }

        Assert.IsFalse(MillerErrorReasons.AreKeptHere);
    }

    [TestMethod]
    public async Task AreKeptHere_AnotherRunAtTheSameTime_IsNotSeen()
    {
        using MillerErrorReasons reasons = MillerErrorReasons.StartRun();
        reasons.AreKept = true;

        bool keptInOtherRun = await Task.Run(() =>
        {
            using MillerErrorReasons other = MillerErrorReasons.StartRun();
            return MillerErrorReasons.AreKeptHere;
        });

        Assert.IsFalse(keptInOtherRun);
        Assert.IsTrue(MillerErrorReasons.AreKeptHere);
    }
}
