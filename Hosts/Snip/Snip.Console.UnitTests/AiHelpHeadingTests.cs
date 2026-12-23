using Snip.Cli;
using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Console;

[TestClass]
public sealed class AiHelpHeadingTests
{
    [TestMethod]
    public void AiHelpAll_EveryRegisteredCommand_HasItsHeadingExactlyOnce()
    {
        string[] headings = [.. LinesOfAiHelp("all").Where(line => line.StartsWith("## snip ", StringComparison.Ordinal))];

        CollectionAssert.AreEqual(
            CommandCatalogue.All.Select(command => command.Name).ToArray(),
            headings.Select(heading => heading.Split(' ')[2]).ToArray());
    }

    [TestMethod]
    public void AiHelpOfOneCommand_EveryRegisteredCommand_StartsWithItsOnlyHeading()
    {
        foreach (ISnipCommand command in CommandCatalogue.All)
        {
            string[] lines = LinesOfAiHelp(command.Name);

            StringAssert.StartsWith(lines[0] + " ", $"## snip {command.Name} ");
            Assert.AreEqual(1, lines.Count(line => line.StartsWith("## snip ", StringComparison.Ordinal)), command.Name);
        }
    }

    private static string[] LinesOfAiHelp(string category)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        SnipInvocation invocation = new(["--ai-help", category], TextReader.Null, output, error, CancellationToken.None);

        int exitCode = SnipCli.Run(CommandCatalogue.All, invocation);

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        Assert.AreEqual(string.Empty, error.ToString());
        return output.ToString().ReplaceLineEndings("\n").Split('\n');
    }
}
