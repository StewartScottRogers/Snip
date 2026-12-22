using Snip.Fzf.Process.Running;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf;

/// <summary>
/// <c>snip fuzzy</c> without <c>-f</c>. The expected answers were measured on fzf 0.76.0 (2026-12-22), on Linux under
/// <c>setsid</c> and <c>script</c> and on Windows as a detached process.
/// </summary>
[TestClass]
public sealed class FzfFinderModeTests
{
    private static readonly FzfKeyEvent Enter = new(FzfKey.Enter, FzfKeyModifiers.None, default, "\r"u8.ToArray());
    private static readonly FzfKeyEvent Escape = new(FzfKey.Escape, FzfKeyModifiers.None, default, "\e"u8.ToArray());

    [TestMethod]
    [DataRow(false, null, "stdin")]
    [DataRow(false, "list", "stdin")]
    [DataRow(true, "list", "command")]
    [DataRow(true, null, "walked")]
    [DataRow(true, "", "walked")]
    public void Run_ReadsStandardInputThenTheDefaultCommandThenTheDirectory(bool inputIsTerminal, string? defaultCommand, string expected)
    {
        string directory = Directory.CreateTempSubdirectory("snip-fzf-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, "walked"), string.Empty);
            ScriptedFinderSystem machine = new() { InputIsTerminal = inputIsTerminal, Directory = directory };
            machine.Commands.Respond(FzfProcessResult.Exited(0, "command\n"));
            if (defaultCommand is not null)
            {
                machine.Variables["FZF_DEFAULT_COMMAND"] = defaultCommand;
            }

            (int exitCode, string output, string error) = machine.Run("stdin\n", "-1");

            Assert.AreEqual(0, exitCode);
            Assert.AreEqual(expected + "\n", output);
            Assert.AreEqual(string.Empty, error);
            Assert.HasCount(expected == "command" ? 1 : 0, machine.Commands.Requests);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    [DataRow(false, null, null, "sh", "-c|list")]
    [DataRow(false, "/bin/zsh", null, "/bin/zsh", "-c|list")]
    [DataRow(false, null, "--with-shell=ruby -e", "ruby", "-e|list")]
    [DataRow(true, "pwsh", null, "pwsh", "-NonInteractive|-NoProfile|-Command|list")]
    public void Run_DefaultCommand_RunsThroughTheShellWithNoVariablesOfItsOwn(bool isWindows, string? shell, string? option, string program, string arguments)
    {
        ScriptedFinderSystem machine = new() { InputIsTerminal = true, IsWindows = isWindows };
        machine.Variables["FZF_DEFAULT_COMMAND"] = "list";
        if (shell is not null)
        {
            machine.Variables["SHELL"] = shell;
        }

        (int exitCode, _, _) = machine.Run(string.Empty, option is null ? ["-0"] : ["-0", option]);

        Assert.AreEqual(1, exitCode);
        FzfProcessRequest request = machine.Commands.Requests.Single();
        Assert.AreEqual(program, request.CommandLine.Program);
        Assert.AreEqual(arguments, string.Join('|', request.CommandLine.Arguments));
        Assert.IsEmpty(request.Environment);
    }

    [TestMethod]
    public void Run_AReloadBoundToStart_IsReadInPlaceOfStandardInput()
    {
        ScriptedFinderSystem machine = new();
        machine.Commands.Respond(FzfProcessResult.Exited(0, "reloaded\n"));

        (int exitCode, string output, _) = machine.Run("stdin\n", "-1", "--bind=start:reload:list");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("reloaded\n", output);
    }

    [TestMethod]
    public void Run_Enter_PrintsTheSelectionAndExitsZero()
    {
        ScriptedFinderSystem machine = new();
        machine.Terminal.Enqueue(Enter);

        (int exitCode, string output, string error) = machine.Run("é\nb\n", "--sync");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("é\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.IsFalse(machine.Terminal.IsRawMode);
        StringAssert.StartsWith(System.Text.Encoding.UTF8.GetString(machine.Terminal.WrittenBytes()), "\e[?1049h");
    }

    [TestMethod]
    public void Run_EnterWhenNothingMatches_ExitsOne()
    {
        ScriptedFinderSystem machine = new();
        machine.Terminal.Enqueue(Enter);

        (int exitCode, string output, _) = machine.Run("a\nb\n", "--sync", "-q", "zz");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
    }

    [TestMethod]
    public void Run_Escape_ExitsWith130()
    {
        ScriptedFinderSystem machine = new();
        machine.Terminal.Enqueue(Escape);

        (int exitCode, string output, string error) = machine.Run("a\nb\n");

        Assert.AreEqual(130, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(string.Empty, error);
        Assert.IsFalse(machine.Terminal.IsRawMode);
    }

    [TestMethod]
    public void Run_Cancelled_ExitsWith130()
    {
        ScriptedFinderSystem machine = new();

        (int exitCode, string output, _) = machine.Run("a\nb\n", new CancellationToken(canceled: true));

        Assert.AreEqual(130, exitCode);
        Assert.AreEqual(string.Empty, output);
    }

    [TestMethod]
    [DataRow(false, "", "inappropriate ioctl for device\n")]
    [DataRow(false, "--sync", "inappropriate ioctl for device\n")]
    [DataRow(false, "--height=~5", "inappropriate ioctl for device\n")]
    [DataRow(false, "--tmux", "inappropriate ioctl for device\n")]
    [DataRow(true, "", "The handle is invalid.\n")]
    public void Run_NoTerminal_PrintsFzfsMessageAndExitsTwo(bool isWindows, string option, string expected)
    {
        ScriptedFinderSystem machine = new() { HasTerminal = false, IsWindows = isWindows };

        (int exitCode, string output, string error) = machine.Run("a\nb\n", option.Length == 0 ? [] : [option]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    [DataRow("-1,-q,a", 0, "a\n")]
    [DataRow("-1,-q,a,--height=~5", 0, "a\n")]
    [DataRow("-0,-q,zz", 1, "")]
    public void Run_SettledBeforeTheFinderIsShown_NeedsNoTerminal(string arguments, int expectedExitCode, string expected)
    {
        ScriptedFinderSystem machine = new() { HasTerminal = false };

        (int exitCode, string output, string error) = machine.Run("a\nb\n", arguments.Split(','));

        Assert.AreEqual(expectedExitCode, exitCode);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow("--listen")]
    [DataRow("--listen=6266")]
    [DataRow("--listen-unsafe=0")]
    [DataRow("--no-listen,--listen")]
    [DataRow("--listen,-1,-q,a")]
    public void Run_Listen_IsRefusedWithExitTwo(string arguments)
    {
        ScriptedFinderSystem machine = new();

        (int exitCode, string output, string error) = machine.Run("a\nb\n", arguments.Split(','));

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("snip fuzzy does not support --listen or --listen-unsafe: snip never opens a network port\n", error);
        Assert.AreEqual(0, machine.Openings);
    }

    [TestMethod]
    public void Run_ListenTakenBack_RunsTheFinder()
    {
        (int exitCode, string output, _) = new ScriptedFinderSystem().Run("a\nb\n", "--listen", "--no-listen", "-1", "-q", "a");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a\n", output);
    }

    [TestMethod]
    public void Run_HistoryFileThatCannotBeUsed_PrintsFzfsMessageAndExitsTwo()
    {
        ScriptedFinderSystem machine = new();
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "history");

        (int exitCode, string output, string error) = machine.Run("a\n", "--history=" + path);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        StringAssert.StartsWith(error, $"invalid history file: open {path}: ");
        StringAssert.EndsWith(error, "\n");
        Assert.AreEqual(0, machine.Openings);
    }
}
