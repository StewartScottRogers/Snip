using Snip.SideEffects;

namespace Snip.Gdu;

/// <summary>Every expected answer was measured from the pinned gdu 6.0.0.</summary>
[TestClass]
public sealed class GduDynamicCompletionTests
{
    private const string NoFileCompletion = "Completion ended with directive: ShellCompDirectiveNoFileComp\n";
    private const string DefaultCompletion = "Completion ended with directive: ShellCompDirectiveDefault\n";

    private const string RootCommands =
        "completion\tGenerate the autocompletion script for the specified shell\nhelp\tHelp about any command\n";

    private const string ShellCommands =
        "bash\tGenerate the autocompletion script for bash\n"
        + "fish\tGenerate the autocompletion script for fish\n"
        + "powershell\tGenerate the autocompletion script for powershell\n"
        + "zsh\tGenerate the autocompletion script for zsh\n";

    [TestMethod]
    [DataRow(RootCommands, "")]
    [DataRow("completion\tGenerate the autocompletion script for the specified shell\n", "c")]
    [DataRow("", "zzz")]
    [DataRow("completion\tGenerate the autocompletion script for the specified shell\n", "--", "c")]
    [DataRow("", "--", "-")]
    [DataRow("", "--", "--foo=c")]
    [DataRow(ShellCommands, "completion", "")]
    [DataRow("zsh\tGenerate the autocompletion script for zsh\n", "completion", "--", "z")]
    [DataRow("", "completion", "x", "")]
    [DataRow("", "completion", "bash", "")]
    [DataRow(RootCommands, "help", "")]
    [DataRow(RootCommands, "help", "foo", "")]
    [DataRow(ShellCommands, "help", "completion", "")]
    [DataRow("", "help", "completion", "bash", "")]
    [DataRow("", "help", "__complete", "")]
    public void Run_Word_OffersTheCommandsGduOffers(string expected, params string[] words) =>
        AssertAnswer(expected + ":4\n", NoFileCompletion, words);

    [TestMethod]
    [DataRow("a", "")]
    [DataRow("-n", "")]
    [DataRow("-np", "c")]
    [DataRow("-n", "--", "c")]
    [DataRow("--top", "")]
    [DataRow("--version=")]
    [DataRow("--t=5")]
    [DataRow("-n", "--=x")]
    [DataRow("--", "--top=5")]
    [DataRow("--", "--top", "b")]
    [DataRow("completion", "bash", "--no-descriptions=")]
    [DataRow("__complete", "")]
    [DataRow("__complete", "-h=")]
    public void Run_WordGduHasNothingFor_LeavesFileNamesToTheShell(params string[] words) =>
        AssertAnswer(":0\n", DefaultCompletion, words);

    [TestMethod]
    [DataRow("--top\tShow only top X largest files in non-interactive mode\n"
        + "--trash-command\tCommand used to move items to trash instead of the built-in trash (e.g. 'trash-put --trash-dir ~/mytrash')\n"
        + "--type\tFile types to include (e.g., --type yaml,json)\n", "--t")]
    [DataRow("-t\tShow only top X largest files in non-interactive mode\n", "-t")]
    [DataRow("--type\tFile types to include (e.g., --type yaml,json)\n", "-T", "a", "--ty")]
    [DataRow("", "-t", "5", "-t")]
    [DataRow("", "--bogus")]
    [DataRow("--max-cores\tSet max cores that Gdu will use, at most 4; 0 leaves it to Go, which follows container limits\n", "--max-c")]
    [DataRow("--help\thelp for help\n-h\thelp for help\n", "help", "-")]
    [DataRow("--help\thelp for bash\n-h\thelp for bash\n--no-descriptions\tdisable completion descriptions\n", "completion", "bash", "-")]
    [DataRow("--help\thelp for bash\n-h\thelp for bash\n", "completion", "bash", "--no-descriptions", "-")]
    [DataRow("--help\thelp for __complete\n-h\thelp for __complete\n", "__complete", "-")]
    [DataRow("--help\n", "__completeNoDesc", "a", "--")]
    public void Run_FlagName_OffersTheFlagsNotYetGiven(string expected, params string[] words) =>
        AssertAnswer(expected + ":4\n", NoFileCompletion, words);

    [TestMethod]
    [DataRow("--help", "")]
    [DataRow("-h=false", "")]
    [DataRow("help", "-h", "-")]
    public void Run_AfterTheHelpFlag_OffersNothing(params string[] words) =>
        AssertAnswer(":4\n", NoFileCompletion, words);

    [TestMethod]
    [DataRow("Error while parsing flags from args [--foo]: unknown flag: --foo", "--foo", "")]
    [DataRow("Error while parsing flags from args [--top x]: invalid argument \"x\" for \"-t, --top\" flag: strconv.ParseInt: parsing \"x\": invalid syntax", "--top", "x", "-")]
    [DataRow("Error while parsing flags from args [--bogus a]: unknown flag: --bogus", "help", "--bogus", "a", "c")]
    [DataRow("Subcommand 'gdu' does not support flag 'foo'", "--foo=")]
    [DataRow("Subcommand 'gdu' does not support flag '-'", "-=x")]
    public void Run_BadFlag_NamesItAndLeavesFileNamesToTheShell(string message, params string[] words) =>
        AssertAnswer(":0\n", $"[Debug] [Error] {message}\n{DefaultCompletion}", words);

    [TestMethod]
    [DataRow("__complete")]
    [DataRow("__completeNoDesc")]
    public void Run_NoWord_FailsAsGduDoes(string command)
    {
        (int exitCode, string output, string error) = new GduTestMachine().Run(command);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("Error: requires at least 1 arg(s), only received 0\n", error);
    }

    [TestMethod]
    [DataRow("completion\n", "__completeNoDesc", null, null)]
    [DataRow("completion\n", "__completeNoDesc", "1", null)]
    [DataRow("completion\n", "__complete", "0", null)]
    [DataRow("completion\n", "__complete", "", "false")]
    [DataRow("completion\tGenerate the autocompletion script for the specified shell\n", "__complete", "1", "false")]
    [DataRow("completion\tGenerate the autocompletion script for the specified shell\n", "__complete", "x", "false")]
    public void Run_DescriptionsTurnedOff_LeavesThemOut(string expected, string command, string? gduSetting, string? cobraSetting)
    {
        GduTestMachine machine = new();
        SetVariable(machine, "GDU_COMPLETION_DESCRIPTIONS", gduSetting);
        SetVariable(machine, "COBRA_COMPLETION_DESCRIPTIONS", cobraSetting);

        string output = machine.Run(command, "c").Output;

        Assert.AreEqual(expected + ":4\n", output);
    }

    [TestMethod]
    public void Run_BadFlagWithADebugFile_AppendsTheMessageToIt()
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-gdu-completion-");
        try
        {
            string debugFile = Path.Combine(temporary.FullName, "debug.txt");
            GduTestMachine machine = new();
            machine.Variables["BASH_COMP_DEBUG_FILE"] = debugFile;

            machine.Run("__complete", "--foo=");
            machine.Run("__complete", "--bar=");

            Assert.AreEqual(
                "[Debug] [Error] Subcommand 'gdu' does not support flag 'foo'\n[Debug] [Error] Subcommand 'gdu' does not support flag 'bar'\n",
                File.ReadAllText(debugFile));
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void Run_BadFlagWithADebugFileWhereFileWritesAreRefused_LeavesItAloneAndIsNoRefusal()
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-gdu-completion-");
        try
        {
            string debugFile = Path.Combine(temporary.FullName, "debug.txt");
            GduTestMachine machine = new();
            machine.Variables["BASH_COMP_DEBUG_FILE"] = debugFile;
            using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

            int exitCode = machine.Run("__complete", "--foo=").ExitCode;

            Assert.AreEqual(0, exitCode);
            Assert.IsFalse(File.Exists(debugFile));
            Assert.IsNull(scope.FirstRefusal);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void Run_BadFlagWithADebugFileThatCannotBeOpened_AnswersAsWithoutOne()
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-gdu-completion-");
        try
        {
            GduTestMachine machine = new();
            machine.Variables["BASH_COMP_DEBUG_FILE"] = Path.Combine(temporary.FullName, "missing", "debug.txt");

            (int exitCode, string output, string error) = machine.Run("__complete", "--foo=");

            Assert.AreEqual(0, exitCode);
            Assert.AreEqual(":0\n", output);
            Assert.AreEqual($"[Debug] [Error] Subcommand 'gdu' does not support flag 'foo'\n{DefaultCompletion}", error);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private static void SetVariable(GduTestMachine machine, string name, string? value)
    {
        if (value is not null)
        {
            machine.Variables[name] = value;
        }
    }

    private static void AssertAnswer(string expectedOutput, string expectedError, string[] words)
    {
        (int exitCode, string output, string error) = new GduTestMachine().Run(["__complete", .. words]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(expectedError, error);
    }
}
