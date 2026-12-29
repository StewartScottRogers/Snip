using System.Text.Json;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary>What a <c>snip_list</c> call without a file lists for no standard input, an empty one and a filled one (ADR-0583).</summary>
[TestClass]
public sealed class SnipToolCatalogueListStandardInputTests
{
    public required TestContext TestContext { get; init; }

    // The working folder is the process's, which a test does not change: -d names it.
    [TestMethod]
    [DataRow("""{"arguments":["-1d","--color=never"]}""", ".\n", DisplayName = "left out")]
    [DataRow("""{"arguments":["-1d","--color=never"],"standardInput":""}""", "", DisplayName = "empty")]
    [DataRow("""{"arguments":["-1d","--color=never"],"standardInput":"..\n"}""", "..\n", DisplayName = "text")]
    public void CallTool_ListWithNoFile_ListsTheWorkingFolderOnlyWithoutStandardInput(string json, string expected)
    {
        SnipToolResult? result = new SnipToolCatalogue(CommandCatalogue.All).CallTool("snip_list", JsonElement.Parse(json), TestContext.CancellationToken);

        Assert.AreEqual(new SnipToolResult(0, expected, string.Empty, IsError: false), result);
    }
}
