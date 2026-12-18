namespace Snip.Fzf.Process.Running;

[TestClass]
public sealed class FzfProcessResultTests
{
    [TestMethod]
    public void Exited_NonZero_HasNotSucceeded()
    {
        FzfProcessResult result = FzfProcessResult.Exited(127, "é\n");

        Assert.IsFalse(result.Succeeded);
        Assert.IsNull(result.StartFailure);
        Assert.AreEqual("é\n", result.StandardOutputText);
    }

    [TestMethod]
    public void NotStarted_Always_HasExitCodeMinusOneAndReason()
    {
        FzfProcessResult result = FzfProcessResult.NotStarted("No such file or directory");

        Assert.AreEqual(-1, result.ExitCode);
        Assert.AreEqual("No such file or directory", result.StartFailure);
        Assert.IsFalse(result.Succeeded);
    }

    [TestMethod]
    public void Succeeded_StartFailureWithExitCodeZero_IsFalse()
    {
        FzfProcessResult result = FzfProcessResult.Exited(0) with { StartFailure = "x" };

        Assert.IsFalse(result.Succeeded);
    }
}
