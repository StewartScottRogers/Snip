using Snip.Command.Abstractions;
using Snip.Gdu.Options;
using Snip.Gdu.Tui;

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
    public void Run_RescanInTheUi_ListsWhatIsThereNow()
    {
        machine.Terminal.Keys = "r";
        machine.Terminal.LaterSteps.Enqueue(new("zebra", "q"));
        machine.Terminal.BeforeKeys = () => machine.Disk.AddFile("/work/t/zebra", 900000);

        (int exitCode, _, _) = machine.Run("t");

        Assert.AreEqual(0, exitCode);
        StringAssert.Contains(machine.Terminal.Written, "zebra");
    }

    // As gdu does (measured): r reads the disk where the export's root was.
    [TestMethod]
    public void Run_RescanInAnImportedExport_ScansTheDirectoryOnTheDisk()
    {
        machine.Terminal.Keys = "r";
        machine.Terminal.LaterSteps.Enqueue(new("two.json", "q"));

        (int exitCode, _, _) = machine.RunWithInput(Export.Replace("/tmp/t", "/work/t/a/b", StringComparison.Ordinal), "-f", "-");

        Assert.AreEqual(0, exitCode);
        StringAssert.Contains(machine.Terminal.Written, "two.json");
    }

    [TestMethod]
    public void Run_PrintedPathWithAControlCharacter_ReplacesIt()
    {
        machine.Terminal.Keys = "Q";

        (_, string output, _) = machine.RunWithInput(Export.Replace("/tmp/t", "/tmp/\\u001bt", StringComparison.Ordinal), "-f", "-");

        Assert.AreEqual("/tmp/\uFFFDt\n", output);
    }

    // As gdu's sanitizePathForDisplay: a byte 9B on its own is a control to a terminal that is not in UTF-8 (ADR-0454).
    [TestMethod]
    public void Run_PrintedPathThatIsNotUtf8_ReplacesEachByte()
    {
        machine.Disk.AddDirectory("/work/d\uDC9B\uDCFF\U0001F480");
        machine.Terminal.Keys = "Q";

        (int exitCode, string output, _) = machine.Run("d\uDC9B\uDCFF\U0001F480");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("/work/d\uFFFD\uFFFD\U0001F480\n", output);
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
    public void Run_TerminalClosedUnderTheUi_IsGdusEndOfFileError()
    {
        machine.Terminal.BeforeKeys = () => throw new EndOfStreamException();

        (int exitCode, _, string error) = machine.Run("t");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("Error: EOF\n", error);
    }

    [TestMethod]
    public void Run_TerminalClosedThatIsAlsoStandardError_StillEndsWithItsExitCode()
    {
        machine.Terminal.BeforeKeys = () => throw new EndOfStreamException();

        Assert.AreEqual(1, RunOnClosedStreams("t"));
    }

    [TestMethod]
    public void Run_QuitWithStandardStreamsClosed_StillEndsWithItsExitCode()
    {
        machine.Terminal.Keys = "Q";

        Assert.AreEqual(0, RunOnClosedStreams("t"));
    }

    private int RunOnClosedStreams(params string[] arguments)
    {
        using ClosedWriter closed = new();
        return machine.Command().Run(new SnipInvocation(arguments, TextReader.Null, closed, closed, CancellationToken.None));
    }

    // Fails every write, as a stream whose terminal was closed does.
    private sealed class ClosedWriter : StringWriter
    {
        public override void Write(char value) => throw new IOException("Input/output error");

        public override void Write(string? value) => throw new IOException("Input/output error");

        public override void Write(char[] buffer, int index, int count) => throw new IOException("Input/output error");

        public override void Write(ReadOnlySpan<char> buffer) => throw new IOException("Input/output error");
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
    public void Run_Mouse_TurnsTheMouseOnForTheUiAndOffAsItEnds()
    {
        (int exitCode, _, _) = machine.Run("--mouse", "t");

        Assert.AreEqual(0, exitCode);
        StringAssert.Contains(machine.Terminal.Written, "\e[?1000h\e[?1002h\e[?1003h\e[?1006h");
        Assert.IsGreaterThan(
            machine.Terminal.Written.LastIndexOf("\e[?1006h", StringComparison.Ordinal),
            machine.Terminal.Written.LastIndexOf("\e[?1006l", StringComparison.Ordinal));
    }

    [TestMethod]
    public void TuiOptions_NoFlags_LeaveTheKeysOn()
    {
        GduTuiOptions options = OptionsFor();

        Assert.IsFalse(options.DeletionIsDisabled || options.DeletionIsDisabledByTimeFilter || options.ViewingIsDisabled || options.LaunchingIsDisabled);
        Assert.AreEqual(string.Empty, options.TrashCommand + options.Shell + options.TimeFilterText);
    }

    [TestMethod]
    public void TuiOptions_FlagsOfTheKeys_ReachTheUi()
    {
        machine.ConfigFiles.Files["/c.yaml"] = "delete-in-background: true\ndelete-in-parallel: true\n";

        GduTuiOptions options = OptionsFor("--config-file=/c.yaml", "--no-delete", "--no-view-file", "--no-spawn-shell", "--shell=zsh", "--trash-command=gio trash");

        Assert.IsTrue(options.DeletionIsDisabled);
        Assert.IsTrue(options.ViewingIsDisabled);
        Assert.IsTrue(options.LaunchingIsDisabled);
        Assert.IsTrue(options.DeletesInBackground);
        Assert.IsTrue(options.DeletesInParallel);
        Assert.AreEqual("zsh", options.Shell);
        Assert.AreEqual("gio trash", options.TrashCommand);
    }

    [TestMethod]
    [DataRow("", true)]
    [DataRow("1", false)]
    public void TuiOptions_TimeFilter_DisablesDeletingUnlessTheEnvironmentAllowsIt(string allowed, bool isDisabled)
    {
        machine.Variables["GDU_ALLOW_DELETE_WITH_FILTER"] = allowed;

        GduTuiOptions options = OptionsFor("--since=2026-01-01");

        Assert.AreEqual(isDisabled, options.DeletionIsDisabledByTimeFilter);
        Assert.AreEqual(" Filtered by: time=mtime; since=2026-01-01 (date-only)", options.TimeFilterText);
    }

    [TestMethod]
    public void TuiOptions_NoStyleNorSorting_IsWhatGduHasByItself()
    {
        GduTuiOptions options = OptionsFor();

        Assert.AreEqual(new GduTuiColours(), options.Colours);
        Assert.IsTrue(options.UseUnicodeBars);
        Assert.IsFalse(options.HeaderIsHidden || options.ShowBarPercentage || options.ShowItemCountBar);
        Assert.AreEqual((string.Empty, string.Empty), (options.SortBy, options.SortOrder));
    }

    [TestMethod]
    public void TuiOptions_EveryStyleAndSortingKey_ReachesTheUi()
    {
        machine.ConfigFiles.Files["/c.yaml"] = """
            style:
              header: {text-color: a1, background-color: a2, hidden: true}
              footer: {text-color: b1, background-color: b2, number-color: b3}
              selected-row: {text-color: c1, background-color: c2}
              marked: {text-color: d1, background-color: d2}
              result-row: {number-color: e1, directory-color: e2}
              progress-modal: {current-item-path-max-len: 5, show-disk-progress-bar: false}
              use-old-size-bar: true
              show-bar-percentage: true
              show-item-count-bar: true
            sorting: {by: mtime, order: asc}
            """;

        GduTuiOptions options = OptionsFor("--config-file=/c.yaml");

        GduTuiColours expected = new()
        {
            HeaderText = "a1",
            HeaderBackground = "a2",
            FooterText = "b1",
            FooterBackground = "b2",
            FooterNumber = "b3",
            SelectedRowText = "c1",
            SelectedRowBackground = "c2",
            MarkedRowText = "d1",
            MarkedRowBackground = "d2",
            RowNumber = "e1",
            DirectoryName = "e2",
        };
        Assert.AreEqual(expected, options.Colours);
        Assert.IsTrue(options.HeaderIsHidden && options.ShowBarPercentage && options.ShowItemCountBar);
        Assert.IsFalse(options.UseUnicodeBars);
        Assert.AreEqual(("mtime", "asc"), (options.SortBy, options.SortOrder));
    }

    [TestMethod]
    public void TuiOptions_NoUnicode_IsAsciiBarsWithoutTheSetting() => Assert.IsFalse(OptionsFor("--no-unicode").UseUnicodeBars);

    [TestMethod]
    [DataRow("style:\n  result-row:\n    number-color: \"\\e]0;hostile\\a\"\n    directory-color: \"\\e[31mhostile\"\n")]
    [DataRow("style:\n  footer: {text-color: \"\\e]0;hostile\\a\", number-color: \"\\e[31mhostile\"}\n")]
    [DataRow("style:\n  header: {text-color: \"\\e]0;hostile\\a\", background-color: \"\\e[31mhostile\"}\n")]
    [DataRow("sorting: {by: \"\\e]0;hostile\\a\\e[31mhostile\"}\n")]
    public void Run_SettingsHoldingEscapeSequences_NeverReachTheTerminalAsSuch(string configuration)
    {
        machine.ConfigFiles.Files["/c.yaml"] = configuration;
        machine.Terminal.WaitsFor = "--- /work/t ---";

        (int exitCode, _, _) = machine.Run("--config-file=/c.yaml", "t");

        Assert.AreEqual(0, exitCode);
        Assert.DoesNotContain("\e]0;hostile", machine.Terminal.Written);
        Assert.DoesNotContain("\e[31mhostile", machine.Terminal.Written);
        Assert.DoesNotContain("\a", machine.Terminal.Written);
    }

    private GduTuiOptions OptionsFor(params string[] arguments)
    {
        GduOptions parsed = GduCommandLine.Parse(arguments, machine.ConfigFiles).Options!;
        SnipInvocation invocation = new(arguments, TextReader.Null, TextWriter.Null, TextWriter.Null, CancellationToken.None);
        return new GduTuiRun(machine.Environment(), invocation, parsed, _ => throw new InvalidOperationException(), (_, _) => throw new InvalidOperationException(), database: null).TuiOptions();
    }
}
