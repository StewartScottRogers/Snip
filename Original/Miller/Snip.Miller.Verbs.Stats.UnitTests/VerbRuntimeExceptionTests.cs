namespace Snip.Miller.Verbs.Stats;

[TestClass]
public sealed class VerbRuntimeExceptionTests
{
    [TestMethod]
    public void Constructor_NoArguments_ExitsOneWithNothingToSay()
    {
        VerbRuntimeException exception = new();

        Assert.AreEqual(string.Empty, exception.StandardErrorText);
        Assert.AreEqual(1, exception.ExitCode);
    }

    [TestMethod]
    public void Constructor_Message_IsTheStandardErrorText()
    {
        VerbRuntimeException exception = new("mlr: failed");

        Assert.AreEqual("mlr: failed", exception.StandardErrorText);
        Assert.AreEqual(1, exception.ExitCode);
    }

    [TestMethod]
    public void Constructor_MessageAndInner_KeepsTheInner()
    {
        InvalidOperationException inner = new("cause");

        VerbRuntimeException exception = new("mlr: failed", inner);

        Assert.AreSame(inner, exception.InnerException);
        Assert.AreEqual("mlr: failed", exception.StandardErrorText);
    }

    [TestMethod]
    public void Constructor_TextAndExitCode_KeepsBoth()
    {
        VerbRuntimeException exception = new("panic: x\n", 2);

        Assert.AreEqual("panic: x\n", exception.StandardErrorText);
        Assert.AreEqual(2, exception.ExitCode);
    }
}
