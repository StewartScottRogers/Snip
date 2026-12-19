namespace Snip.Miller.VerbWiring;

[TestClass]
public sealed class MillerVerbAnswerTests
{
    [TestMethod]
    public void Failed_MessageWithoutNewline_GetsOne()
    {
        MillerVerbAnswer answer = MillerVerbAnswer.Failed("mlr x: bad", 2);

        Assert.AreEqual((false, string.Empty, "mlr x: bad\n", 2), (answer.Continues, answer.StandardOutput, answer.StandardError, answer.ExitCode));
    }

    [TestMethod]
    public void Help_PrintsTheUsageAndExitsZero()
    {
        MillerVerbAnswer answer = MillerVerbAnswer.Help("Usage: mlr x\n");

        Assert.AreEqual((false, "Usage: mlr x\n", string.Empty, 0), (answer.Continues, answer.StandardOutput, answer.StandardError, answer.ExitCode));
    }
}
