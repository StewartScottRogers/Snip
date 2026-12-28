using System.Text;
using Snip.Command.Abstractions;
using Snip.Fzf.Process.Running;
using Snip.SideEffects;

namespace Snip.Fzf;

/// <summary>
/// The popup of <c>--tmux</c> and <c>--popup</c>, against scripted <c>tmux</c> and <c>zellij</c>. The command lines are those
/// fzf 0.76.0 gave stand-ins of both, measured on Linux, save that <c>sh</c> gets the script itself where fzf's Zellij
/// command first exports what it needs to zoom and label the pane.
/// </summary>
[TestClass]
public sealed class FzfPopupRunTests
{
    private const string Where = "/work/#1;";

    [TestMethod]
    public void TmuxGetsFzfsPopupAndItsSelectionAndExitCodeComeBack()
    {
        Popup popup = new() { ExitCode = 1, Written = "alpha\n" };

        (int exitCode, string output, string error) = popup.Run("--tmux", "-q", "alp");

        Assert.AreEqual((1, "alpha\n", string.Empty), (exitCode, output, error));
        CollectionAssert.AreEqual(
            (string[])["display-popup", "-E", "-d", @"/work/##1\;", "-B", "-xC", "-yC", "-w50%", "-h50%", "sh", popup.ScriptPath],
            popup.Arguments("tmux"));
        StringAssert.Contains(popup.Script, "\n'/opt/snip' 'fuzzy' '--bind=ctrl-z:ignore' '--tmux' '-q' 'alp' '--border=rounded' '--no-popup' '--no-height' --proxy-script \"$0\" < '");
        Assert.IsFalse(Directory.Exists(popup.Directory));
    }

    [TestMethod]
    public void TmuxGetsAnOrdinaryDirectoryAsItIs()
    {
        Popup popup = new() { WorkingDirectory = "/work" };

        popup.Run("--tmux");

        Assert.AreEqual("/work", popup.Arguments("tmux")[3]);
    }

    [TestMethod]
    [DataRow("--tmux=top,40%,10", "-B -xC -y0 -w40% -h10")]
    [DataRow("--tmux=bottom", "-B -xC -y9999 -w100% -h50%")]
    [DataRow("--tmux=left,border-native", "-x0 -yC -w50% -h100%")]
    [DataRow("--popup=right", "-B -xR -yC -w50% -h100%")]
    public void TmuxPlacesThePopupAsFzfDoes(string option, string expected)
    {
        Popup popup = new();

        popup.Run(option);

        Assert.AreEqual(expected, string.Join(' ', popup.Arguments("tmux")[4..^2]));
    }

    [TestMethod]
    [DataRow("--tmux", "--name= -- ", "--width 50% --height 50%")]
    [DataRow("--tmux=top,30", "--name= -y 0 -- ", "--width 100% --height 30")]
    [DataRow("--tmux=bottom", "--name= -y 9999 -- ", "--width 100% --height 50%")]
    [DataRow("--tmux=left", "--name= -x 0 -- ", "--width 50% --height 100%")]
    [DataRow("--tmux=right", "--name= -x 9999 -- ", "--width 50% --height 100%")]
    public void ZellijGetsFzfsFloatingPane(string option, string placed, string size)
    {
        Popup popup = new() { Zellij = true };

        popup.Run(option);

        string[] parts = placed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        CollectionAssert.AreEqual(
            (string[])["run", "--floating", "--close-on-exit", "--block-until-exit", "--cwd", Where, .. parts[..^1], .. size.Split(' '), "--", "sh", popup.ScriptPath],
            popup.Arguments("zellij"));
    }

    [TestMethod]
    public void ZellijNamesThePaneAfterTheBorderLabelAndItsSelectionComesBack()
    {
        Popup popup = new() { Zellij = true, ExitCode = 130, Written = "beta\n" };

        (int exitCode, string output, _) = popup.Run("--tmux", "--border-label=\u001b[31mred\u001b[0m x");

        Assert.AreEqual((130, "beta\n"), (exitCode, output));
        CollectionAssert.Contains(popup.Arguments("zellij"), "--name=red x");
        StringAssert.Contains(popup.Script, "'--bind=ctrl-z:ignore' '--margin=0,1' '--tmux'");
    }

    [TestMethod]
    public void ZellijPaneHasNoBorderWhenTheFinderDrawsTheOneAskedFor()
    {
        Popup popup = new() { Zellij = true };

        popup.Run("--tmux", "--border=rounded", "--border-label=L");

        CollectionAssert.Contains(popup.Arguments("zellij"), "--borderless");
        Assert.IsFalse(popup.Script.Contains("--margin", StringComparison.Ordinal));
        Assert.IsFalse(popup.Script.Contains("'--border=rounded' '--no-popup' '--no-height' --border", StringComparison.Ordinal));
    }

    [TestMethod]
    public void NativeBorderWithABorderStyleLeavesTheLabelToTheFinderAndAMarginOfItsOwnStays()
    {
        Popup popup = new() { Zellij = true };

        popup.Run("--tmux=border-native", "--border=rounded", "--border-label=L", "--margin=1");

        CollectionAssert.Contains(popup.Arguments("zellij"), "--name=");
        Assert.IsFalse(popup.Script.Contains("--margin=0,1", StringComparison.Ordinal));
    }

    [TestMethod]
    public void TheEnvironmentReachesTheShellOnlyInsideQuotes()
    {
        Popup popup = new();
        popup.Environment["HOSTILE"] = "a'b $(boom) `boom` ; \"\n' | boom";
        popup.Environment["not a name; boom"] = "1";
        popup.Environment["NEWLINE\n"] = "1";
        popup.Environment["__FZF_INTERNAL_X"] = "1";
        popup.Environment["BASH_FUNC_f'x%%"] = "() { echo 'hi'; }; boom";

        popup.Run("--tmux", "-q", "'; boom; '");

        StringAssert.StartsWith(popup.Script, "FZF_DEFAULT_COMMAND=\nFZF_DEFAULT_OPTS=\nFZF_DEFAULT_OPTS_FILE=\n");
        StringAssert.Contains(popup.Script, "export HOSTILE='a'\\''b $(boom) `boom` ; \"\n'\\'' | boom'\n");
        StringAssert.Contains(popup.Script, "\nenv 'BASH_FUNC_f'\\''x%%=() { echo '\\''hi'\\''; }; boom' '/opt/snip' ");
        StringAssert.Contains(popup.Script, "'-q' ''\\''; boom; '\\'''");
        Assert.IsFalse(popup.Script.Contains("not a name", StringComparison.Ordinal));
        Assert.IsFalse(popup.Script.Contains("NEWLINE", StringComparison.Ordinal));
        Assert.IsFalse(popup.Script.Contains("__FZF_INTERNAL_X", StringComparison.Ordinal));
    }

    [TestMethod]
    public void StandardInputGoesThroughAPipeThatOnlyThisUserCanOpen()
    {
        Popup popup = new();

        popup.Run("--tmux");

        string pipe = Path.Combine(popup.Directory, "input");
        CollectionAssert.AreEqual((string[])["-m", "600", pipe], popup.Arguments("mkfifo"));
        FzfProcessRequest feeder = popup.Requests.Single(request => request.CommandLine.Program == "sh");
        CollectionAssert.AreEqual((string[])["-c", "exec cat > \"$1\"", "sh", pipe], feeder.CommandLine.Arguments.ToArray());
        Assert.AreEqual(FzfInputMode.Inherit, feeder.StandardInputMode);
        StringAssert.Contains(popup.Script, " < " + FzfPopupPlan.Quote(pipe) + " > " + FzfPopupPlan.Quote(Path.Combine(popup.Directory, "output")) + "\n");
    }

    [TestMethod]
    public void TerminalOnStandardInputStaysWithTheFinderInThePopup()
    {
        Popup popup = new() { InputIsTerminal = true };

        popup.Run("--tmux");

        Assert.AreEqual("tmux", popup.Requests.Single().CommandLine.Program);
        Assert.IsFalse(popup.Script.Contains(" < ", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("--tmux --height 40%")]
    [DataRow("--height 40% --tmux --height=50%")]
    [DataRow("--tmux --no-tmux")]
    [DataRow("--height 40%")]
    public void HeightAfterThePopupOrNoPopupDrawsHere(string arguments)
    {
        Popup popup = new();

        (int exitCode, _, _) = popup.Run([.. arguments.Split(' '), "-0", "-q", "zzz"]);

        Assert.AreEqual(1, exitCode);
        Assert.IsEmpty(popup.Requests);
    }

    [TestMethod]
    [DataRow("--height 40% --tmux")]
    [DataRow("--tmux --height 40% --no-height")]
    public void PopupAfterTheHeightOpens(string arguments)
    {
        Popup popup = new();

        popup.Run(arguments.Split(' '));

        Assert.IsNotNull(popup.Arguments("tmux"));
    }

    [TestMethod]
    [DataRow(false, true, DisplayName = "outside tmux and Zellij")]
    [DataRow(true, false, DisplayName = "a host that gave a text as standard input")]
    public void NoMultiplexerOrAnotherHostsInputDrawsHere(bool inMultiplexer, bool inputIsOwn)
    {
        Popup popup = new() { InMultiplexer = inMultiplexer, InputIsOwn = inputIsOwn };

        (int exitCode, _, _) = popup.Run("--tmux", "-0", "-q", "zzz");

        Assert.AreEqual(1, exitCode);
        Assert.IsEmpty(popup.Requests);
    }

    [TestMethod]
    public void RefusedProgramLeavesNoDirectoryPipeOrProcess()
    {
        Popup popup = new();
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        (int exitCode, _, string error) = popup.Run("--tmux");

        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(error, "running 'tmux'");
        Assert.IsNull(popup.DirectoryMade);
        Assert.IsEmpty(popup.Requests);
    }

    [TestMethod]
    public void RefusedFileWriteLeavesNoFileOrDirectory()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-fzf-test-");
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => FzfPopupFiles.Create(directory.FullName));

        Assert.IsFalse(Directory.Exists(directory.FullName));
    }

    [TestMethod]
    public void ProgramThatCannotStartEndsWithNothingAndExitCodeZeroAsInFzf()
    {
        Popup popup = new() { StartFailure = "no tmux" };

        Assert.AreEqual((0, string.Empty, string.Empty), popup.Run("--tmux"));
        Assert.IsFalse(Directory.Exists(popup.Directory));
    }

    [TestMethod]
    [DataRow(null, "bad\n")]
    [DataRow("no mkfifo", null)]
    public void PipeThatCannotBeMadeIsAnErrorAndNothingIsLeft(string? startFailure, string? standardError)
    {
        Popup popup = new()
        {
            PipeResult = startFailure is null
                ? new FzfProcessResult(1, default, Encoding.UTF8.GetBytes(standardError!))
                : FzfProcessResult.NotStarted(startFailure),
        };

        (int exitCode, _, string error) = popup.Run("--tmux");

        Assert.AreEqual((2, (startFailure ?? "bad") + "\n"), (exitCode, error));
        Assert.IsFalse(Directory.Exists(popup.Directory));
    }

    [TestMethod]
    public void DirectoryThatCannotBeMadeIsAnError()
    {
        Popup popup = new() { DirectoryFailure = "no room" };

        Assert.AreEqual((2, string.Empty, "no room\n"), popup.Run("--tmux"));
    }

    [TestMethod]
    public void EndSignalStopsThePopupAndRemovesWhatWasMade()
    {
        Popup popup = new() { Signal = 15 };

        (int exitCode, _, _) = popup.Run("--tmux");

        Assert.AreEqual(143, exitCode);
        Assert.IsFalse(Directory.Exists(popup.Directory));
    }

    [TestMethod]
    public void CancelledRunIsAbortedAndRemovesWhatWasMade()
    {
        using CancellationTokenSource cancellation = new();
        Popup popup = new() { WhileOpen = cancellation.Cancel };

        (int exitCode, _, _) = popup.Run(cancellation.Token, "--tmux");

        Assert.AreEqual(130, exitCode);
        Assert.IsFalse(Directory.Exists(popup.Directory));
    }

    [TestMethod]
    public void BecomeOfTheFinderInThePopupRunsOutsideIt()
    {
        Popup popup = new() { ExitCode = 126, HandedBack = "sh\u00002\u0000-c\u0000echo hi\u0000FZF_QUERY=a=b" };
        popup.BecomeResult = FzfProcessResult.Exited(7);

        (int exitCode, _, _) = popup.Run("--tmux");

        Assert.AreEqual(7, exitCode);
        FzfProcessRequest become = popup.Requests[^1];
        CollectionAssert.AreEqual((string[])["-c", "echo hi"], become.CommandLine.Arguments.ToArray());
        CollectionAssert.AreEqual((KeyValuePair<string, string>[])[KeyValuePair.Create("FZF_QUERY", "a=b")], become.Environment.ToArray());
        Assert.AreEqual((FzfInputMode.Terminal, FzfOutputMode.Inherit), (become.StandardInputMode, become.StandardOutput));
    }

    [TestMethod]
    public void BecomeThatCannotStartSaysSo()
    {
        Popup popup = new() { ExitCode = 126, HandedBack = "sh\u00000", BecomeResult = FzfProcessResult.NotStarted("no sh") };

        Assert.AreEqual((127, string.Empty, "fzf (become): no sh\n"), popup.Run("--tmux"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("sh\u0000x")]
    [DataRow("sh\u0000-1")]
    [DataRow("sh\u00003\u0000a")]
    public void ExitCode126WithoutACommandIsAnError(string handedBack)
    {
        Popup popup = new() { ExitCode = 126, HandedBack = handedBack };

        Assert.AreEqual((2, string.Empty, "invalid become command\n"), popup.Run("--tmux"));
    }

    [TestMethod]
    public void FinderInThePopupWritesBecomesCommandToTheFileBesideItsScript()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-fzf-test-");
        string script = Path.Combine(directory.FullName, "script");
        string file = FzfPopupBecome.FileFor(script);
        File.WriteAllText(file, string.Empty);
        try
        {
            ScriptedFinderSystem system = new();

            (int exitCode, _, _) = system.Run("a\n", "--bind", "load:become(echo {q})", "-q", "a", "--tmux", "--proxy-script", script);

            Assert.AreEqual(126, exitCode);
            Assert.IsEmpty(system.Commands.Requests);
            FzfProcessRequest? handedBack = FzfPopupBecome.Read(File.ReadAllBytes(file));
            Assert.IsNotNull(handedBack);
            StringAssert.Contains(handedBack.CommandLine.Arguments[^1], "echo");
            Assert.IsTrue(handedBack.Environment.Any(variable => variable.Key == "FZF_QUERY"));
            Assert.IsTrue(handedBack.ReplacesFinder);
        }
        finally
        {
            File.Delete(file);
            directory.Delete();
        }
    }

    [TestMethod]
    public async Task FinderInThePopupRunsOtherCommandsAndWritesNoFileWhenRefused()
    {
        ScriptedProcessRunner commands = new();
        FzfPopupBecome.Runner runner = new(commands, Path.Combine(Path.GetTempPath(), "snip-fzf-no-such-file"));
        FzfProcessRequest preview = new(FzfCommandLine.Of("sh"));
        await runner.RunAsync(preview, CancellationToken.None);
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        FzfProcessResult refused = await runner.RunAsync(
            preview with { StandardOutput = FzfOutputMode.Inherit, StandardError = FzfOutputMode.Inherit }, CancellationToken.None);

        StringAssert.Contains(refused.StartFailure, "writing the file");
        Assert.HasCount(1, commands.Requests);
    }

    [TestMethod]
    [DataRow("/usr/bin/snip", "/usr/bin/snip")]
    [DataRow(null, "snip")]
    public void OwnCommandIsTheExecutable(string? processPath, string expected) =>
        CollectionAssert.AreEqual((string[])[expected], FzfPopupMachine.CommandStartingThisProgram(processPath, ["/x/snip.dll"]).ToArray());

    [TestMethod]
    public void OwnCommandUnderDotnetNamesTheAssembly() =>
        CollectionAssert.AreEqual(
            (string[])["/usr/bin/dotnet", Path.GetFullPath("snip.dll")],
            FzfPopupMachine.CommandStartingThisProgram("/usr/bin/dotnet", ["snip.dll"]).ToArray());

    /// <summary>A machine inside tmux or Zellij whose programs are scripted: the popup writes what the test says.</summary>
    private sealed class Popup : IFzfProcessRunner
    {
        private Action<int>? onSignal;

        public bool Zellij { get; init; }

        public string WorkingDirectory { get; init; } = Where;

        public bool InMultiplexer { get; init; } = true;

        public bool InputIsOwn { get; init; } = true;

        public bool InputIsTerminal { get; init; }

        public int ExitCode { get; init; }

        public string Written { get; init; } = string.Empty;

        public string? HandedBack { get; init; }

        public string? StartFailure { get; init; }

        public string? DirectoryFailure { get; init; }

        public FzfProcessResult PipeResult { get; init; } = FzfProcessResult.Exited(0);

        public FzfProcessResult BecomeResult { get; set; } = FzfProcessResult.Exited(0);

        public int Signal { get; init; }

        public Action? WhileOpen { get; init; }

        public Dictionary<string, string> Environment { get; } = new() { ["HOME"] = "/home/u" };

        public List<FzfProcessRequest> Requests { get; } = [];

        public string Script { get; private set; } = string.Empty;

        public string ScriptPath { get; private set; } = string.Empty;

        public string? DirectoryMade { get; private set; }

        public string Directory => DirectoryMade!;


        public string[] Arguments(string program) =>
            [.. Requests.Single(request => request.CommandLine.Program == program).CommandLine.Arguments];

        public (int ExitCode, string Output, string Error) Run(params string[] arguments) => Run(CancellationToken.None, arguments);

        public (int ExitCode, string Output, string Error) Run(CancellationToken cancellation, params string[] arguments)
        {
            ScriptedFinderSystem scripted = new() { InputIsTerminal = InputIsTerminal };
            if (InMultiplexer)
            {
                scripted.Variables[Zellij ? "ZELLIJ" : "TMUX"] = "0";
            }

            FzfPopupMachine machine = new(
                _ => InputIsOwn,
                () => Environment,
                ["/opt/snip"],
                WorkingDirectory,
                MakeDirectory,
                handler =>
                {
                    onSignal = handler;
                    return new StringReader(string.Empty);
                });
            FzfCommand command = new(_ => null, path => throw new AssertFailedException(path), scripted.ToSystem() with { ProcessRunner = this, Popup = machine });
            using StringReader input = new("alpha\n");
            using StringWriter output = new();
            using StringWriter error = new();
            int exitCode = command.Run(new SnipInvocation(arguments, input, output, error, cancellation));
            return (exitCode, output.ToString(), error.ToString());
        }

        public async Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (Requests)
            {
                Requests.Add(request);
            }

            return request.CommandLine.Program switch
            {
                "mkfifo" => PipeResult,
                "tmux" or "zellij" => await OpenAsync(request, cancellationToken),
                "sh" when request.CommandLine.Arguments is [_, "exec cat > \"$1\"", ..] => await FeedAsync(cancellationToken),
                _ => BecomeResult,
            };
        }

        // cat stays until the popup is gone.
        private static async Task<FzfProcessResult> FeedAsync(CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return FzfProcessResult.Exited(0);
        }

        private async Task<FzfProcessResult> OpenAsync(FzfProcessRequest request, CancellationToken cancellationToken)
        {
            ScriptPath = request.CommandLine.Arguments[^1];
            Script = await File.ReadAllTextAsync(ScriptPath, cancellationToken);
            if (StartFailure is not null)
            {
                return FzfProcessResult.NotStarted(StartFailure);
            }

            if (Signal != 0)
            {
                onSignal!(Signal);
            }

            WhileOpen?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();
            await File.WriteAllTextAsync(Path.Combine(Directory, "output"), Written, cancellationToken);
            if (HandedBack is not null)
            {
                await File.WriteAllTextAsync(FzfPopupBecome.FileFor(ScriptPath), HandedBack, cancellationToken);
            }

            return FzfProcessResult.Exited(ExitCode);
        }

        private string MakeDirectory()
        {
            if (DirectoryFailure is not null)
            {
                throw new IOException(DirectoryFailure);
            }

            DirectoryMade = System.IO.Directory.CreateTempSubdirectory("snip-fzf-test-").FullName;
            return DirectoryMade;
        }
    }
}
