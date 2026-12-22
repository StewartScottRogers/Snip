using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Finder.Output;

namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfFinderEndingTests
{
    private readonly FzfFinderEnding ending = new(new FzfSelectionWriter(new MemoryStream(), FinderRun.OptionsOf()));

    [TestMethod]
    public void IsCompleted_BeforeAnythingEndsTheFinder_IsFalse() => Assert.IsFalse(ending.IsCompleted);

    [TestMethod]
    public void IsCompleted_AnAbort_IsFalseWhateverIsAskedAfter()
    {
        ending.RequestExit(FzfExitRequest.Abort);
        ending.RequestExit(FzfExitRequest.PrintQuery("x"));

        Assert.IsTrue(ending.IsRequested);
        Assert.IsFalse(ending.IsCompleted);
    }

    [TestMethod]
    public void IsCompleted_APrintedQuery_IsTrueWhateverIsAskedAfter()
    {
        ending.RequestExit(FzfExitRequest.PrintQuery("x"));
        ending.RequestExit(FzfExitRequest.Abort);

        Assert.IsTrue(ending.IsCompleted);
    }

    [TestMethod]
    public void IsCompleted_ACommandSuchAsBecome_IsTrue()
    {
        ending.RequestEnd(_ => ValueTask.FromResult(5));

        Assert.IsTrue(ending.IsCompleted);
    }
}
