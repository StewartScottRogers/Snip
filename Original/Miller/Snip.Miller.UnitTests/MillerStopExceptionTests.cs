namespace Snip.Miller;

[TestClass]
public sealed class MillerStopExceptionTests
{
    [TestMethod]
    public void Constructors_KeepTheStandardErrorText()
    {
        InvalidOperationException inner = new();

        Assert.AreEqual("mlr: stopped.\n", new MillerStopException().StandardErrorText);
        Assert.AreEqual("mlr: x\n", new MillerStopException("mlr: x\n").StandardErrorText);
        MillerStopException withInner = new("mlr: y\n", inner);
        Assert.AreEqual(("mlr: y\n", inner), (withInner.StandardErrorText, withInner.InnerException));
        Assert.AreEqual((1, false), (withInner.ExitCode, withInner.EndsLaterVerbs));
    }
}
