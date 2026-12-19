namespace Snip.Fzf.Process.Running;

[TestClass]
public sealed class FzfCommandLineTests
{
    [TestMethod]
    public void Of_ProgramAndArguments_PassesEachAsOneWordInFzfsGroup()
    {
        FzfCommandLine commandLine = FzfCommandLine.Of("cygpath", "-w", "/usr/bin/bash");

        Assert.AreEqual("cygpath", commandLine.Program);
        CollectionAssert.AreEqual(new[] { "-w", "/usr/bin/bash" }, commandLine.Arguments.ToArray());
        Assert.IsNull(commandLine.RawArguments);
        Assert.IsFalse(commandLine.NewProcessGroup);
    }
}
