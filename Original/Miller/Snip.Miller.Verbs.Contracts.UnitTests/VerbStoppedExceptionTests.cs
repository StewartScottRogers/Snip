namespace Snip.Miller.Verbs.Contracts;

[TestClass]
public sealed class VerbStoppedExceptionTests
{
    [TestMethod]
    public void StandardErrorText_EachConstructor_IsTheTextGiven()
    {
        InvalidOperationException cause = new();

        Assert.AreEqual("mlr: stopped.\n", new VerbStoppedException().StandardErrorText);
        Assert.AreEqual("mlr: couldn't parse \"\" as number.", new VerbStoppedException("mlr: couldn't parse \"\" as number.").StandardErrorText);
        VerbStoppedException caused = new("mlr: x\n", cause);
        Assert.AreEqual("mlr: x\n", caused.StandardErrorText);
        Assert.AreSame(cause, caused.InnerException);
        Assert.AreEqual(string.Empty, caused.StandardOutputText);
        Assert.AreEqual("mlr: x\n", new VerbStoppedException("mlr: x\n") { StandardOutputText = "mlr: x\n" }.StandardOutputText);
    }

    [TestMethod]
    public void ExitCode_NotGiven_IsOne()
    {
        Assert.AreEqual(1, new VerbStoppedException("mlr: x\n").ExitCode);
        Assert.AreEqual(2, new VerbStoppedException("panic: x\n") { ExitCode = 2 }.ExitCode);
    }
}
