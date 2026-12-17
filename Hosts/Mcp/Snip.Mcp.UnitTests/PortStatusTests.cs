using Snip.Command.Abstractions;

namespace Snip.Mcp;

[TestClass]
public sealed class PortStatusTests
{
    [TestMethod]
    public void AnswersNotYetPorted_CommandReportsNotYetPorted_ReturnsTrue()
    {
        Assert.IsTrue(PortStatus.AnswersNotYetPorted(new FakeCommand(NotYetPorted.Report)));
    }

    [TestMethod]
    public void AnswersNotYetPorted_CommandWritesItsVersion_ReturnsFalse()
    {
        List<string> arguments = [];
        FakeCommand command = new((_, invocation) =>
        {
            arguments.AddRange(invocation.Arguments);
            invocation.Output.WriteLine("upstream 1.0");
            return 0;
        });

        bool notYetPorted = PortStatus.AnswersNotYetPorted(command);

        Assert.IsFalse(notYetPorted);
        CollectionAssert.AreEqual(new[] { "--version" }, arguments);
    }

    [TestMethod]
    public void AnswersNotYetPorted_CommandRefusesVersionWithTheSameExitCode_ReturnsFalse()
    {
        FakeCommand command = new((_, invocation) =>
        {
            invocation.Error.WriteLine("upstream: unknown option --version");
            return SnipExitCodes.UsageError;
        });

        Assert.IsFalse(PortStatus.AnswersNotYetPorted(command));
    }
}
