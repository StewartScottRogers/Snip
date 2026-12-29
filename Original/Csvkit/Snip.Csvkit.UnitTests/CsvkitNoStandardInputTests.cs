using Snip.Command.Abstractions;

namespace Snip.Csvkit;

/// <summary>What a csvkit tool without a file does when a host's caller gave no standard input, and when it gave a text (ADR-0584).</summary>
[TestClass]
public sealed class CsvkitNoStandardInputTests
{
    [TestMethod]
    public void Run_NoFileAndNoStandardInput_SaysThereIsNoInputAsAtATerminal()
    {
        using NoStandardInputReader input = new();

        (int exitCode, _, string error) = Run(input);

        Assert.AreEqual((0, "No input file or piped data provided. Waiting for standard input:\n"), (exitCode, error.ReplaceLineEndings("\n")));
    }

    [TestMethod]
    public void Run_NoFileWithAPipedText_ReadsIt()
    {
        using PipedTextReader input = new("a,b\n1,2\n");

        (int exitCode, string output, string error) = Run(input);

        Assert.AreEqual((0, "b\n2\n", string.Empty), (exitCode, output, error));
    }

    // -e keeps a PYTHONIOENCODING of the test run's own shell out of it (ADR-0527).
    private static (int ExitCode, string Output, string Error) Run(TextReader input)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = new CsvkitCommand().Run(new SnipInvocation(["csvcut", "-e", "utf-8", "-c", "b"], input, output, error, CancellationToken.None));
        return (exitCode, output.ToString().ReplaceLineEndings("\n"), error.ToString());
    }
}
