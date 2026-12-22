using Snip.Command.Abstractions;
using Snip.Fzf.Options;

namespace Snip.Fzf;

[TestClass]
public sealed class FzfCommandTests
{
    private const string Candidates = "src/main.rs\nsrc/sub/lib.rs\ndocs/readme.md\ndata.json\nMain.go\n";

    // None of these runs may take the terminal of whoever runs the tests.
    private static FzfFinderSystem Machine => new ScriptedFinderSystem { HasTerminal = false }.ToSystem();

    private static (int ExitCode, string Output, string Error) Run(string input, params string[] arguments) =>
        RunWith(new FzfCommand(_ => null, path => throw new AssertFailedException(path), Machine), input, arguments);

    private static (int ExitCode, string Output, string Error) RunWith(FzfCommand command, string input, params string[] arguments)
    {
        using StringReader reader = new(input);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = command.Run(new SnipInvocation(arguments, reader, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        FzfCommand command = new();

        Assert.AreEqual("fuzzy", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("fzf", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/junegunn/fzf"), command.Upstream.Repository);
        Assert.IsTrue(command.IsPorted);
    }

    [TestMethod]
    public void AiHelp_ListsTheOptionsAndExitCodes()
    {
        string help = new FzfCommand().AiHelp;

        StringAssert.StartsWith(help, "## snip fuzzy (fzf 0.76.0)");
        StringAssert.Contains(help, "`-f`, `--filter <query>`");
        StringAssert.Contains(help, "`--tiebreak");
        StringAssert.Contains(help, "Exit codes: 0 at least one match, 1 no match, 2 an error");
    }

    [TestMethod]
    public void Run_Filter_PrintsFzfsRanking()
    {
        (int exitCode, string output, string error) = Run(Candidates, "-f", "main");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("Main.go\nsrc/main.rs\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_FilterWithNoMatch_ExitsOne()
    {
        (int exitCode, string output, _) = Run(Candidates, "-f", "zzz");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
    }

    [TestMethod]
    [DataRow("-e,-f,mn", "", 1)]
    [DataRow("-f,Main", "Main.go\n", 0)]
    [DataRow("-f,main,+i", "src/main.rs\n", 0)]
    [DataRow("-f,!rs", "docs/readme.md\ndata.json\nMain.go\n", 0)]
    [DataRow("-f,rs,--scheme=path", "src/sub/lib.rs\nsrc/main.rs\n", 0)]
    [DataRow("-f,rs,--no-sort", "src/main.rs\nsrc/sub/lib.rs\n", 0)]
    [DataRow("-f,main,--print-query", "main\nMain.go\nsrc/main.rs\n", 0)]
    [DataRow("-f,main,--print0", "Main.go\0src/main.rs\0", 0)]
    [DataRow("-f,m,-n,2,-d,/", "src/main.rs\ndocs/readme.md\n", 0)]
    [DataRow("-f,main,--with-nth=2..,-d,/", "src/main.rs\n", 0)]
    [DataRow("-f,main,--accept-nth=1,-d,/", "Main.go\nsrc\n", 0)]
    [DataRow("-f,main,--accept-nth={1}x,-d,/", "Main.gox\nsrcx\n", 0)]
    [DataRow("-f,main,--accept-nth={n}:{-1},-d,/", "4:Main.go\n0:main.rs\n", 0)]
    [DataRow("-f,main,--with-nth={1}x,-d,/", "Main.go\n", 0)]
    [DataRow("-f,main,--header-lines=1", "Main.go\n", 0)]
    [DataRow("-f,main,--tail=1", "Main.go\n", 0)]
    [DataRow("-f,main,--literal,--tac,--ansi", "Main.go\nsrc/main.rs\n", 0)]
    [DataRow("-f,main,--read0", Candidates + "\n", 0)]
    public void Run_FilterOptions_MatchFzf(string arguments, string expected, int expectedExitCode)
    {
        (int exitCode, string output, _) = Run(Candidates, arguments.Split(','));

        Assert.AreEqual(expectedExitCode, exitCode);
        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow("--nope", "unknown option: --nope\n")]
    [DataRow("-f,x,--tiebreak=bogus", "invalid sort criterion: bogus\n")]
    [DataRow("-f,x,--scheme=bad", "invalid scoring scheme: bad (expected: default|path|history)\n")]
    public void Run_OptionError_PrintsFzfsMessageAndExitsTwo(string arguments, string expected)
    {
        (int exitCode, string output, string error) = Run(Candidates, arguments.Split(','));

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void Run_DefaultOptions_ComeFromTheEnvironmentAndFile()
    {
        Dictionary<string, string> environment = new() { ["FZF_DEFAULT_OPTS_FILE"] = "opts", ["FZF_DEFAULT_OPTS"] = "--no-sort" };
        FzfCommand command = new(name => environment.GetValueOrDefault(name), _ => new FzfDefaultOptionsFile("--tac\n", null), Machine);

        (int exitCode, string output, _) = RunWith(command, Candidates, "-f", "rs");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("src/sub/lib.rs\nsrc/main.rs\n", output);
    }

    [TestMethod]
    public void Run_DefaultOptionsError_IsPrefixed()
    {
        FzfCommand command = new(name => name == "FZF_DEFAULT_OPTS" ? "--nope" : null, _ => throw new AssertFailedException(), Machine);

        (int exitCode, _, string error) = RunWith(command, Candidates, "-f", "rs");

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("$FZF_DEFAULT_OPTS: unknown option: --nope\n", error);
    }

    [TestMethod]
    public void Run_Version_PrintsFzfsVersionLine()
    {
        (int exitCode, string output, _) = Run(string.Empty, "-f", "x", "--help", "--version");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("0.76.0 (96b2a980)\n", output);
    }

    [TestMethod]
    public void Run_Help_PrintsFzfsHelpText()
    {
        (int exitCode, string output, _) = Run(string.Empty, "--version", "--help");

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "fzf is an interactive filter program for any kind of list.\n\n");
        StringAssert.Contains(output, "Usage: fzf [options]\n");
        StringAssert.EndsWith(output, "    FZF_API_KEY              X-API-Key header for HTTP server (--listen)\n\n");
        Assert.IsFalse(output.Contains('\r', StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("--man")]
    [DataRow("-f,x,--help,--man")]
    [DataRow("--version,--bash,--man")]
    public void Run_Man_PrintsFzfsManualPageSource(string arguments)
    {
        (int exitCode, string output, string error) = Run(Candidates, arguments.Split(','));

        // Measured: fzf 0.76.0 --man with no man program (Windows) prints 88,609 bytes, 2,475 lines, this SHA-256.
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
        StringAssert.StartsWith(output, ".ig\nThe MIT License (MIT)\n\nCopyright (c) 2013-2026 Junegunn Choi\n");
        StringAssert.EndsWith(output, "\n.SH LICENSE\nMIT\n");
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(output);
        Assert.AreEqual(88609, bytes.Length);
        Assert.AreEqual(2475, output.Count(c => c == '\n'));
        Assert.AreEqual("622950385b26a28b779cab9e2891b689a79de50d441f5959b92a104935b656ae", Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes)));
    }

    [TestMethod]
    public void AiHelp_ListsMan() =>
        StringAssert.Contains(new FzfCommand().AiHelp, "`--man`: fzf's version line, help text and manual page source");

    [TestMethod]
    [DataRow("--bash", "### key-bindings.bash ###\n", "### end: completion.bash ###\n", 29083, 941, "9f7acbb3df07a7bf03a61cd5a74e57c45c3f18158850f263df855e2bf10bdb4f")]
    [DataRow("--zsh", "### key-bindings.zsh ###\n", "### end: completion.zsh ###\n", 24114, 684, "89071cae065b2dcd239e92ba0c5dbf7f257623dd6b98c121a309b38f0abcb99a")]
    [DataRow("--fish", "### key-bindings.fish ###\n", "### end: completion.fish ###\n", 19153, 510, "0d40fb7daf2a054de2332257399a0e0a5f69a7812a3f71fcc518a65100065c14")]
    [DataRow("--nushell", "### key-bindings.nu ###\n", "### end: completion.nu ###\n", 30809, 717, "862f608a8fffb5701bde1130885282db2fbc3fe0dc3edc7f8c04375f7acef777")]
    public void Run_ShellOption_PrintsFzfsShellIntegrationScript(string option, string firstLine, string lastLine, int length, int lines, string sha256)
    {
        (int exitCode, string output, string error) = Run(Candidates, option);

        // Measured: fzf 0.76.0 prints these bytes on Windows and on Linux alike, nothing on stderr, exit 0.
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
        StringAssert.StartsWith(output, firstLine);
        StringAssert.EndsWith(output, lastLine);
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(output);
        Assert.AreEqual(length, bytes.Length);
        Assert.AreEqual(lines, output.Count(c => c == '\n'));
        Assert.AreEqual(sha256, Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes)));
    }

    [TestMethod]
    [DataRow("--bash,--zsh", "### key-bindings.zsh ###\n")]
    [DataRow("--zsh,--bash", "### key-bindings.bash ###\n")]
    [DataRow("--fish,--nushell", "### key-bindings.nu ###\n")]
    [DataRow("--man,--bash", "### key-bindings.bash ###\n")]
    [DataRow("--help,--zsh", "### key-bindings.zsh ###\n")]
    [DataRow("--version,--fish", "### key-bindings.fish ###\n")]
    [DataRow("--bash,--man,--zsh", "### key-bindings.zsh ###\n")]
    [DataRow("-f,x,--bash", "### key-bindings.bash ###\n")]
    [DataRow("--bash,-f,x", "### key-bindings.bash ###\n")]
    [DataRow("--bash,--height,10", "### key-bindings.bash ###\n")]
    [DataRow("--bash,--man", ".ig\n")]
    [DataRow("--zsh,--help", "fzf is an interactive filter program for any kind of list.\n")]
    [DataRow("--fish,--version", "0.76.0 (96b2a980)\n")]
    public void Run_ShellOptionWithOthers_TheLastOfThemWins(string arguments, string expectedStart)
    {
        (int exitCode, string output, string error) = Run(Candidates, arguments.Split(','));

        // Measured with fzf 0.76.0: the last of --version, --help, --man and the shell options wins; -f does not.
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
        StringAssert.StartsWith(output, expectedStart);
    }

    [TestMethod]
    public void Run_ShellOptionInDefaultOptions_PrintsTheScript()
    {
        FzfCommand command = new(name => name == "FZF_DEFAULT_OPTS" ? "--zsh" : null, path => throw new AssertFailedException(path), Machine);

        (int exitCode, string output, _) = RunWith(command, Candidates, "--fish");

        // Measured: FZF_DEFAULT_OPTS=--zsh fzf --fish prints the fish script, exit 0.
        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "### key-bindings.fish ###\n");
    }

    [TestMethod]
    public void Run_ShellOptionWithUnknownOption_ReportsTheUnknownOption()
    {
        (int exitCode, string output, string error) = Run(Candidates, "--bash", "--nope");

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("unknown option: --nope\n", error);
    }

    [TestMethod]
    public void AiHelp_ListsTheShellOptions() =>
        StringAssert.Contains(new FzfCommand().AiHelp, "`--bash`, `--zsh`, `--fish`, `--nushell`: print fzf's");

    [TestMethod]
    [DataRow("--with-nth={1}x")]
    [DataRow]
    public void Run_WithoutFilter_RunsTheInteractiveFinder(params string[] arguments)
    {
        (int exitCode, string output, string error) = Run(Candidates, arguments);

        // Here it has no terminal, which is as far as fzf gets too; FzfFinderModeTests give it one.
        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("inappropriate ioctl for device\n", error);
    }

    [TestMethod]
    public void Help_NamesListenAsUnsupported()
    {
        (_, string help, _) = Run(string.Empty, "--help");
        string aiHelp = new FzfCommand().AiHelp;

        StringAssert.Contains(help, "(snip supports no form of --listen: it never opens a network port)\n");
        StringAssert.Contains(help, "fzf is an interactive filter program");
        StringAssert.Contains(aiHelp, "Without `-f` it is fzf's interactive finder");
        StringAssert.Contains(aiHelp, "Not supported: `--listen` and `--listen-unsafe` exit 2");
        Assert.IsFalse(aiHelp.Contains("not yet ported", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Run_NullInvocation_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfCommand().Run(null!));
}
