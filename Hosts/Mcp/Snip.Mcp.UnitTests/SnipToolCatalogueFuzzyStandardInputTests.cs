using System.Text.Json;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary>
/// What a <c>snip_fuzzy</c> call with <c>-f</c> matches for no standard input, an empty one and a filled one, and that it starts no
/// program for any of them (ADR-0584, ADR-0213). One test sets a variable of this process, so none runs beside another.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class SnipToolCatalogueFuzzyStandardInputTests
{
    private const string DefaultCommand = "FZF_DEFAULT_COMMAND";

    private DirectoryInfo folder = null!;
    private string? previousCommand;

    public required TestContext TestContext { get; init; }

    private string Marker => Path.Join(folder.FullName, "marker");

    [TestInitialize]
    public void CreateFolder()
    {
        previousCommand = Environment.GetEnvironmentVariable(DefaultCommand);
        folder = Directory.CreateTempSubdirectory("snip-mcp-fuzzy-");
        File.WriteAllText(Path.Join(folder.FullName, "walked.zq"), string.Empty);
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        Environment.SetEnvironmentVariable(DefaultCommand, previousCommand);
        folder.Delete(recursive: true);
    }

    [TestMethod]
    public void CallTool_FilterWithNoStandardInput_WalksAndLeavesTheDefaultCommandUnrun()
    {
        Environment.SetEnvironmentVariable(DefaultCommand, $"echo x> \"{Marker}\"");

        SnipToolResult result = Call(null, "-f", "walked.zq$");

        Assert.AreEqual(new SnipToolResult(0, Path.Join(folder.FullName, "walked.zq") + "\n", string.Empty, IsError: false), result);
        Assert.IsFalse(File.Exists(Marker));
    }

    [TestMethod]
    [DataRow("", 1, "", DisplayName = "empty")]
    [DataRow("walked.zq in text\n", 0, "walked.zq in text\n", DisplayName = "text")]
    public void CallTool_FilterWithAGivenText_MatchesTheTextAlone(string text, int expectedExitCode, string expected)
    {
        SnipToolResult result = Call(text, "-f", "walked");

        Assert.AreEqual(new SnipToolResult(expectedExitCode, expected, string.Empty, IsError: false), result);
    }

    [TestMethod]
    public void CallTool_FilterWithAReloadAtStartAndNoStandardInput_LeavesNothingBehind()
    {
        SnipToolResult result = Call(null, "-f", "walked", "--bind", $"start:reload:echo x> \"{Marker}\"");

        Assert.AreEqual(string.Empty, result.StandardOutput);
        Assert.IsFalse(File.Exists(Marker));
    }

    private SnipToolResult Call(string? standardInput, params string[] arguments)
    {
        Dictionary<string, object> call = new() { ["arguments"] = (string[])[.. arguments, $"--walker-root={folder.FullName}"] };
        if (standardInput is not null)
        {
            call["standardInput"] = standardInput;
        }

        return new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects)
            .CallTool("snip_fuzzy", JsonElement.Parse(JsonSerializer.Serialize(call)), TestContext.CancellationToken)!;
    }
}
