namespace Snip.Gdu;

[TestClass]
public sealed class GduCobraCommandTests
{
    private static readonly GduCobraCommand Root = GduCobraCommand.For(new GduCommandTarget(GduCommandKind.Root, null, []), 4);

    [TestMethod]
    [DataRow("top", "t", true, false, "Show only top X largest files in non-interactive mode")]
    [DataRow("depth", "", true, false, "Show directory structure up to specified depth in non-interactive mode (0 means the flag is ignored); also limits entries inside browsed archives")]
    [DataRow("mouse", "", false, false, "Use mouse")]
    [DataRow("config-file", "", true, false, "Read config from file (default is $HOME/.gdu.yaml)")]
    [DataRow("log-file", "l", true, false, "Path to a logfile")]
    [DataRow("web-open", "", false, false, "Open the web UI in the default browser on start")]
    [DataRow("ignore-dirs", "i", true, true, "Paths to ignore (separated by comma). Can be absolute or relative to current directory")]
    public void For_Root_ReadsEachFlagFromTheHelp(string name, string shorthand, bool takesValue, bool repeatable, string usage)
    {
        GduCobraFlag flag = Root.FindFlag(name)!;

        Assert.AreEqual(shorthand, flag.Shorthand);
        Assert.AreEqual(takesValue, flag.TakesValue);
        Assert.AreEqual(repeatable, flag.IsRepeatable);
        Assert.AreEqual(usage, flag.Usage);
    }

    [TestMethod]
    [DataRow("t", "top")]
    [DataRow("T", "type")]
    [DataRow("si", "si")]
    [DataRow("q", null)]
    [DataRow("bogus", null)]
    public void FindFlag_OneLetter_IsAShorthand(string name, string? expected) =>
        Assert.AreEqual(expected, Root.FindFlag(name)?.Name);

    [TestMethod]
    [DataRow("Root", null, "gdu", "completion,help")]
    [DataRow("Help", null, "help", "")]
    [DataRow("Completion", null, "completion", "bash,fish,powershell,zsh")]
    [DataRow("CompletionShell", "zsh", "zsh", "")]
    [DataRow("DynamicCompletion", null, "__complete", "")]
    [DataRow("DynamicCompletionWithoutDescriptions", null, "__complete", "")]
    public void For_EachCommand_NamesItAndItsSubcommands(string kind, string? shell, string name, string subcommands)
    {
        GduCobraCommand command = GduCobraCommand.For(new GduCommandTarget(Enum.Parse<GduCommandKind>(kind), shell, []), 4);

        Assert.AreEqual(name, command.Name);
        Assert.AreEqual(subcommands, string.Join(',', command.Subcommands.Select(subcommand => subcommand.Name)));
    }
}
