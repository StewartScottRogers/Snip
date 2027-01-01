using Snip.Cli;
using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Console.AiHelpPromises;

/// <summary>
/// Runs every command line and option that <c>snip --ai-help</c> names (ADR-0386), in an empty directory and as the MCP server
/// does: nothing writes a file, starts a program or opens the terminal.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class AiHelpPromisesTests
{
    private const string NoSuchOption = "--snip-no-such-option";

    private string previousDirectory = string.Empty;
    private DirectoryInfo emptyDirectory = null!;

    public static IEnumerable<object[]> CommandNames => CommandCatalogue.All.Select(command => new object[] { command.Name });

    [TestInitialize]
    public void EnterEmptyDirectory()
    {
        previousDirectory = Environment.CurrentDirectory;
        emptyDirectory = Directory.CreateTempSubdirectory("snip-ai-help-");
        Environment.CurrentDirectory = emptyDirectory.FullName;
    }

    [TestCleanup]
    public void LeaveEmptyDirectory()
    {
        Environment.CurrentDirectory = previousDirectory;
        emptyDirectory.Delete(recursive: true);
    }

    [TestMethod]
    [DynamicData(nameof(CommandNames))]
    public void AiHelpOfOneCommand_EachCommandLineAndOption_IsTakenOrRefusedAsItSays(string command)
    {
        IReadOnlyList<AiHelpPromise> promises = new AiHelpPromiseReader(command).Read(AiHelp(command));

        Assert.IsNotEmpty(promises);
        AssertKept(promises);
    }

    [TestMethod]
    [DataRow]
    [DataRow("exit-codes")]
    [DataRow("output")]
    public void AiHelpAboutSnip_EachCommandLineAndOption_IsTaken(params string[] category)
    {
        IReadOnlyList<AiHelpPromise> promises = new AiHelpPromiseReader(string.Empty).Read(AiHelp(category));

        Assert.IsNotEmpty(promises);
        AssertKept(promises);
    }

    // Without this a command whose refusal Find does not know would pass whatever its help says.
    [TestMethod]
    [DynamicData(nameof(CommandNames))]
    public void Find_OptionThatNoCommandHas_IsRefusedByTheCommandAndEachPartWithOptionsOfItsOwn(string command)
    {
        foreach (string[] part in AiHelpPromiseReader.Owners(AiHelp(command)).Select(owner => (string[])[command, owner]).Prepend([command]))
        {
            Assert.IsNotNull(FindRefusal([.. part, NoSuchOption]), $"snip {string.Join(' ', part)} {NoSuchOption}");
        }
    }

    [TestMethod]
    [DataRow("Usage: `snip find [--output <file>]`", "--output")]
    [DataRow("- `-e`, `--output text|json`: the form.", "--output")]
    [DataRow("- `--color never|sometimes`: when to colour.", "sometimes")]
    [DataRow("See `printf x | snip fnd -e cs`.", "fnd")]
    [DataRow("Not yet ported (exit 2): `--hidden`.", "is taken")]
    [DataRow("Options work. Not yet ported: `--no-such`.", null)]
    [DataRow("- `-e <ext>`, `--color auto|always`: `snip find -t f` and `snip find <pattern>`.", null)]
    public void FindBreach_TextAboutSnipFind_TellsWhatItGetsWrong(string text, string? breach)
    {
        string? found = new AiHelpPromiseReader("find").Read(text).Select(FindBreach).FirstOrDefault(broken => broken is not null);

        StringAssert.Contains(found ?? "kept", breach ?? "kept");
    }

    // snip diff words its refusals as GNU diff does on each system, so both must be known on either.
    [TestMethod]
    [DataRow("diff: unknown option -- snip-no-such-option")]
    [DataRow("diff: unrecognized option '--snip-no-such-option'")]
    [DataRow("diff: invalid option -- 'Q'")]
    public void Find_RefusalInGnuDiffsWords_IsFound(string error)
    {
        Assert.IsNotNull(AiHelpRefusal.Find(["diff", NoSuchOption], error));
    }

    private static void AssertKept(IReadOnlyList<AiHelpPromise> promises)
    {
        string[] broken = [.. promises.Select(FindBreach).OfType<string>().Distinct()];

        Assert.IsEmpty(broken, Environment.NewLine + string.Join(Environment.NewLine, broken));
    }

    // Taken when one owner takes every attempt.
    private static string? FindBreach(AiHelpPromise promise)
    {
        string? refusal = null;
        foreach (IReadOnlyList<string[]> attempts in promise.Attempts)
        {
            refusal = attempts.Select(DescribeRefusal).FirstOrDefault(found => found is not null);
            if (refusal is null)
            {
                break;
            }
        }

        return (promise.IsRefusal, refusal) switch
        {
            (true, null) => $"`{promise.Text}` is said to be refused, and is taken",
            (false, not null) when !(promise.IsUnixOnly && OperatingSystem.IsWindows()) => $"`{promise.Text}` is refused: {refusal}",
            _ => null,
        };
    }

    private static string? DescribeRefusal(string[] arguments) =>
        FindRefusal(arguments) is string refusal ? $"snip {string.Join(' ', arguments)}: {refusal}" : null;

    private static string? FindRefusal(string[] arguments) => AiHelpRefusal.Find(arguments, Run(arguments).Error);

    private static string AiHelp(params string[] category)
    {
        (string output, string error) = Run(["--ai-help", .. category]);
        Assert.AreEqual(string.Empty, error);
        return output;
    }

    private static (string Output, string Error) Run(string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        SnipInvocation invocation = new(arguments, TextReader.Null, output, error, CancellationToken.None);
        SnipCli.Run(CommandCatalogue.AllWithoutSideEffects, invocation);
        return (output.ToString(), error.ToString());
    }
}
