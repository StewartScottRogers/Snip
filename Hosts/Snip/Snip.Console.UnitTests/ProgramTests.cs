using Snip.Command.Abstractions;

namespace Snip.Console;

[TestClass]
public sealed class ProgramTests
{
    [TestMethod]
    public void Main_Version_Succeeds()
    {
        int exitCode = Program.Main(["--version"]);

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
    }
}
