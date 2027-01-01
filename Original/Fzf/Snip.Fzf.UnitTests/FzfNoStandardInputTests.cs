using Snip.Command.Abstractions;

namespace Snip.Fzf;

/// <summary>Where <c>snip fuzzy</c> takes its candidates from when a host's caller gave no standard input, and when it gave a text (ADR-0584).</summary>
[TestClass]
public sealed class FzfNoStandardInputTests
{
    private DirectoryInfo folder = null!;

    [TestInitialize]
    public void CreateFolder()
    {
        folder = Directory.CreateTempSubdirectory("snip-fzf-input-");
        File.WriteAllText(Path.Join(folder.FullName, "walked.zq"), string.Empty);
    }

    [TestCleanup]
    public void DeleteFolder() => folder.Delete(recursive: true);

    [TestMethod]
    public void Run_FilterWithNoStandardInput_MatchesTheFilesOfTheWorkingFolder()
    {
        using NoStandardInputReader input = new();

        (int exitCode, string output) = Run(new ScriptedFinderSystem { Directory = folder.FullName }, input, "-f", "walked");

        Assert.AreEqual((0, "walked.zq\n"), (exitCode, output));
    }

    [TestMethod]
    [DataRow("", 1, "", DisplayName = "empty")]
    [DataRow("walked in text\n", 0, "walked in text\n", DisplayName = "text")]
    public void Run_FilterWithAGivenText_MatchesTheTextAlone(string text, int expectedExitCode, string expected)
    {
        using PipedTextReader input = new(text);

        (int exitCode, string output) = Run(new ScriptedFinderSystem { Directory = folder.FullName }, input, "-f", "walked");

        Assert.AreEqual((expectedExitCode, expected), (exitCode, output));
    }

    [TestMethod]
    public void Run_FilterWithNoStandardInputAndADefaultCommand_RunsTheCommand()
    {
        ScriptedFinderSystem system = new() { Directory = folder.FullName };
        system.Variables["FZF_DEFAULT_COMMAND"] = "list-them";
        using NoStandardInputReader input = new();

        Run(system, input, "-f", "walked");

        StringAssert.Contains(string.Join(' ', system.Commands.Requests[^1].CommandLine.Arguments), "list-them");
    }

    [TestMethod]
    public void Run_SelectOneWithNoStandardInput_SelectsTheOnlyFileOfTheWorkingFolder()
    {
        using NoStandardInputReader input = new();

        (int exitCode, string output) = Run(new ScriptedFinderSystem { Directory = folder.FullName, HasTerminal = false }, input, "-1", "--sync");

        Assert.AreEqual((0, "walked.zq\n"), (exitCode, output));
    }

    private static (int ExitCode, string Output) Run(ScriptedFinderSystem system, TextReader input, params string[] arguments)
    {
        FzfCommand command = new(_ => null, path => throw new AssertFailedException(path), system.ToSystem());
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = command.Run(new SnipInvocation(arguments, input, output, error, CancellationToken.None));
        Assert.AreEqual(string.Empty, error.ToString());
        return (exitCode, output.ToString());
    }
}
