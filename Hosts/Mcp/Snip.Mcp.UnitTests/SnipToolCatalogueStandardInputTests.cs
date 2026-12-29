using System.Text.Json;
using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary>What a call with no <c>standardInput</c>, an empty one and a filled one each mean (ADR-0582).</summary>
[TestClass]
public sealed class SnipToolCatalogueStandardInputTests
{
    public required TestContext TestContext { get; init; }

    [TestMethod]
    public void CallTool_SearchWithEmptyStandardInput_SearchesItAndReadsNoFile()
    {
        SnipToolResult result = Search("""{"arguments":["--debug","TODO"],"standardInput":""}""");

        Assert.AreEqual((1, string.Empty), (result.ExitCode, result.StandardOutput));
        StringAssert.Contains(result.StandardError, "heuristic chose to search stdin");
    }

    // The working folder is the process's, which a test does not change: --debug tells what a search without a path chose.
    [TestMethod]
    public void CallTool_SearchWithNoStandardInput_SearchesTheWorkingFolder()
    {
        SnipToolResult result = Search("""{"arguments":["--debug","--max-depth","0","TODO"]}""");

        StringAssert.Contains(result.StandardError, "heuristic chose to search ./");
    }

    [TestMethod]
    public void CallTool_SearchWithAFilledStandardInput_SearchesIt()
    {
        SnipToolResult result = Search("""{"arguments":["TODO"],"standardInput":"a TODO\nb\n"}""");

        Assert.AreEqual(new SnipToolResult(0, "a TODO\n", string.Empty, IsError: false), result);
    }

    [TestMethod]
    [DataRow("""{"arguments":["TODO","-"]}""", DisplayName = "left out")]
    [DataRow("""{"arguments":["TODO","-"],"standardInput":""}""", DisplayName = "empty")]
    public void CallTool_SearchOfDash_SearchesStandardInput(string json)
    {
        SnipToolResult result = Search(json);

        Assert.AreEqual(new SnipToolResult(1, string.Empty, string.Empty, IsError: false), result);
    }

    [TestMethod]
    [DataRow("{}", false, DisplayName = "left out")]
    [DataRow("""{"standardInput":""}""", true, DisplayName = "empty")]
    [DataRow("""{"standardInput":"a"}""", true, DisplayName = "text")]
    public void CallTool_StandardInput_IsPipedOnlyWhenTheCallGivesIt(string json, bool expectedIsPiped)
    {
        List<bool> isPiped = [];
        FakeCommand command = new((_, invocation) =>
        {
            isPiped.Add(invocation.Input is PipedTextReader);
            return 0;
        });

        new SnipToolCatalogue([command]).CallTool("snip_sample", JsonElement.Parse(json), TestContext.CancellationToken);

        Assert.AreSequenceEqual([expectedIsPiped], isPiped);
    }

    [TestMethod]
    [DataRow("null", DisplayName = "null")]
    [DataRow("0", DisplayName = "number")]
    [DataRow("false", DisplayName = "boolean")]
    [DataRow("[]", DisplayName = "array")]
    [DataRow("{}", DisplayName = "object")]
    public void CallTool_StandardInputThatIsNoString_IsRefusedAndNothingIsSearched(string value)
    {
        SnipToolResult result = Search($$"""{"arguments":["TODO"],"standardInput":{{value}}}""");

        Assert.AreEqual(
            new SnipToolResult(SnipExitCodes.UsageError, string.Empty, "snip_search: 'standardInput' must be a string.", IsError: true),
            result);
    }

    [TestMethod]
    public void ListTools_InputSchema_SaysWhatALeftOutAndAnEmptyStandardInputEachMean()
    {
        JsonElement schema = new SnipToolCatalogue(CommandCatalogue.All).ListTools()[0].InputSchema;

        Assert.AreEqual(
            "Text the command reads as standard input, as if piped to it. \"\" is empty piped input: a search without a path searches it, finds nothing and returns exit code 1. Left out, there is no standard input: a search without a path searches the working folder, a list without a file lists it, fuzzy -f matches the files in it, a csv tool without a file answers as at a terminal where nothing is typed, and a command that reads standard input all the same reads nothing from it.",
            schema.GetProperty("properties").GetProperty("standardInput").GetProperty("description").GetString());
    }

    private SnipToolResult Search(string json) =>
        new SnipToolCatalogue(CommandCatalogue.All).CallTool("snip_search", JsonElement.Parse(json), TestContext.CancellationToken)!;
}
