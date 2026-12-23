namespace Snip.Miller.Verbs.Fields;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class RemoveEmptyColumnsVerbTests
{
    [TestMethod]
    public void Run_Records_LoseTheFieldsEmptyInAllOfThem()
    {
        VerbTestRun run = new(RemoveEmptyColumnsVerb.Entry);

        Assert.AreEqual("a=1\na=\nd=5\n", run.Run("a=1,b=\na=,b=,c=\nd=5\n"));
        Assert.AreSequenceEqual(new long[] { 1, 2, 3 }, run.Contexts.Select(context => context.RecordNumber));
    }
}
