namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdCommandOutcomeTests
{
    [TestMethod]
    public void Succeeded_EachOutcome_IsTrueOnlyForExitZero()
    {
        bool[] answers =
        [
            FdCommandOutcome.Exited(0).Succeeded,
            FdCommandOutcome.Exited(3).Succeeded,
            FdCommandOutcome.ProgramNotFound().Succeeded,
            FdCommandOutcome.LaunchFailed("no").Succeeded,
        ];

        CollectionAssert.AreEqual(new[] { true, false, false, false }, answers);
    }

    [TestMethod]
    public void LaunchFailed_Message_IsKept()
    {
        FdCommandOutcome outcome = FdCommandOutcome.LaunchFailed("bad image");

        Assert.AreEqual(new FdCommandOutcome(FdCommandOutcomeKind.LaunchFailed, 0, "bad image"), outcome);
    }
}
