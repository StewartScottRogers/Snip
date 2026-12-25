using Snip.Command.Abstractions;

namespace Snip.Gdu;

[TestClass]
public sealed class GduSubcommandRunTests
{
    [TestMethod]
    [DataRow("help", "Pretty fast disk usage analyzer", "help")]
    [DataRow("help", "Pretty fast disk usage analyzer", "help", "bogus")]
    [DataRow("help", "Pretty fast disk usage analyzer", "help", "__complete")]
    [DataRow("help", "Help provides help for any command", "help", "help")]
    [DataRow("help", "Help provides help for any command", "help", "-h")]
    [DataRow("help", "Help provides help for any command", "help", "completion", "-h=true")]
    [DataRow("help", "Generate the autocompletion script for gdu for the specified shell.", "help", "completion")]
    [DataRow("help", "Generate the autocompletion script for gdu for the specified shell.", "help", "--help=false", "--", "completion")]
    [DataRow("help", "Generate the autocompletion script for the bash shell.", "help", "completion", "bash", "extra")]
    [DataRow("completion", "Generate the autocompletion script for gdu for the specified shell.", "completion")]
    [DataRow("completion", "Generate the autocompletion script for gdu for the specified shell.", "completion", "-h", "bash")]
    [DataRow("completion", "Generate the autocompletion script for the zsh shell.", "completion", "zsh", "-h")]
    [DataRow("completion", "Generate the autocompletion script for the fish shell.", "completion", "fish", "-hh", "x")]
    [DataRow("completion", "Generate the autocompletion script for powershell.", "completion", "powershell", "--help")]
    [DataRow("completion", "# bash completion V2 for gdu", "completion", "bash", "--")]
    [DataRow("completion", "# fish completion for gdu", "completion", "fish", "--no-descriptions=0", "--help=F")]
    public void Run_Subcommand_PrintsWhatGduPrints(string _, string expectedStart, params string[] arguments)
    {
        (int exitCode, string output, string error) = Run(arguments);

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, expectedStart);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_CompletionWithoutDescriptions_AsksForCompletionsWithoutDescriptions()
    {
        string withDescriptions = Run("completion", "powershell").Output;

        string withoutDescriptions = Run("completion", "powershell", "--no-descriptions").Output;

        StringAssert.Contains(withDescriptions, "$RequestComp=\"$Program __complete $Arguments\"");
        Assert.AreEqual(withDescriptions.Replace(" __complete ", " __completeNoDesc ", StringComparison.Ordinal), withoutDescriptions);
    }

    [TestMethod]
    [DataRow("unknown command \"extra\" for \"gdu completion bash\"", "completion", "bash", "extra")]
    [DataRow("unknown command \"x\" for \"gdu completion bash\"", "completion", "bash", "--", "x")]
    [DataRow("unknown flag: --bogus", "help", "--bogus")]
    [DataRow("unknown flag: --no-descriptions", "completion", "--no-descriptions")]
    [DataRow("unknown shorthand flag: 'x' in -x", "completion", "bash", "-hx")]
    [DataRow("unknown shorthand flag: '=' in -=", "help", "-h=")]
    [DataRow("bad flag syntax: ---x", "help", "---x")]
    [DataRow("bad flag syntax: --=x", "help", "--=x")]
    [DataRow("invalid argument \"x\" for \"-h, --help\" flag: strconv.ParseBool: parsing \"x\": invalid syntax", "help", "--help=x")]
    [DataRow("invalid argument \"x\" for \"--no-descriptions\" flag: strconv.ParseBool: parsing \"x\": invalid syntax", "completion", "bash", "--no-descriptions=x")]
    public void Run_BadCommandLine_PrintsGdusErrorAndExitsOne(string message, params string[] arguments)
    {
        (int exitCode, string output, string error) = Run(arguments);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual($"Error: {message}\n", error);
    }

    private static (int ExitCode, string Output, string Error) Run(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = GduSubcommandRun.Run(GduCommandFinder.Find(arguments), new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None), new GduTestMachine().Environment());
        return (exitCode, output.ToString(), error.ToString());
    }
}
