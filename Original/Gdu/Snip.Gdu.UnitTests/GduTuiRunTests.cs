using Snip.Command.Abstractions;

namespace Snip.Gdu;

[TestClass]
public sealed class GduTuiRunTests
{
    private const string Export = """[1,2,{"progname":"gdu"},[{"name":"/tmp/t"},{"name":"f","asize":5,"dsize":5}]]""";

    // What gdu writes on standard error as it quits.
    private const string ClearedProgress = "\e]9;4;0;0\e\\";

    private readonly GduTestMachine machine = new() { OutputIsTerminal = true };

    [TestMethod]
    public void Run_OutputIsATerminal_ShowsTheUiUntilQ()
    {
        (int exitCode, string output, string error) = machine.Run("t");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(ClearedProgress, error);
        StringAssert.Contains(machine.Terminal.Written, "--- /work/t ---");
    }

    [TestMethod]
    public void Run_Interactive_ShowsTheUiThoughOutputIsNotATerminal()
    {
        machine.OutputIsTerminal = false;
        machine.Terminal.Keys = "Q";

        (int exitCode, string output, _) = machine.Run("--interactive", "t");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("/work/t\n", output);
    }

    [TestMethod]
    public void Run_PrintedPathWithAControlCharacter_ReplacesIt()
    {
        machine.Terminal.Keys = "Q";

        (_, string output, _) = machine.RunWithInput(Export.Replace("/tmp/t", "/tmp/\\u001bt", StringComparison.Ordinal), "-f", "-");

        Assert.AreEqual("/tmp/\uFFFDt\n", output);
    }

    [TestMethod]
    public void Run_MissingRoot_FailsBeforeTheUi()
    {
        (int exitCode, _, string error) = machine.Run("nosuch");

        Assert.AreEqual(1, exitCode);
        StringAssert.StartsWith(error, "Error: ");
        Assert.AreEqual(string.Empty, machine.Terminal.Written);
    }

    [TestMethod]
    public void Run_NoTerminalToOpen_IsGdusScreenError()
    {
        machine.Terminal.OpenFailure = new IOException("no console");

        (int exitCode, _, string error) = machine.Run("t");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("Error: error creating screen: no console\n", error);
    }

    [TestMethod]
    public void Run_ExportThatIsNotJson_ShowsTheErrorInTheUi()
    {
        machine.Terminal.WaitsFor = "Error";
        machine.Terminal.Keys = "\rq";

        (int exitCode, _, string error) = machine.RunWithInput("{", "-f", "-");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(ClearedProgress, error);
    }

    [TestMethod]
    public void Run_ExportThatCannotBeOpened_FailsBeforeTheUi()
    {
        (int exitCode, _, string error) = machine.Run("-f", "in.json");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("Error: opening input file: open in.json: no such file or directory\n", error);
        Assert.AreEqual(string.Empty, machine.Terminal.Written);
    }

    [TestMethod]
    public void Run_OptionOfTheUiNotYetPorted_SaysSo()
    {
        (int exitCode, _, string error) = machine.Run("--mouse", "t");

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        StringAssert.Contains(error, "not yet ported from gdu");
    }
}
