using System.Text.Json;
using Snip.Api;
using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary>
/// .NET reads a byte of the server's working folder that is not UTF-8 as U+FFFD, so a command that opens its files through .NET would show
/// the files of the folder whose name holds U+FFFD there. Such a command is not run (ADR-0491).
/// </summary>
[TestClass]
[DoNotParallelize]
[OSCondition(OperatingSystems.Linux)]
public sealed class SnipToolCatalogueUnreadableWorkingFolderTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("csv", "csvlook", "f")]
    [DataRow("data", "--json", "cat", "f")]
    [DataRow("data", "-I", "--json", "put", "$x = 1", "f")]
    [DataRow("fuzzy", "--filter", "x")]
    [DataRow("json", ".", "f")]
    [DataRow("view", "f")]
    public void CallTool_RelativePathInAWorkingFolderThatIsNotUtf8_NeitherReadsNorWritesTheFolderBesideIt(string command, params string[] args)
    {
        using UnreadableWorkingFolder folders = new();

        SnipToolResult? result = Call(command, args);

        Assert.AreEqual(
            new SnipToolResult(SnipExitCodes.UsageError, string.Empty, $"snip {command}: the working folder's path is not UTF-8, so the files of another folder could be taken for those in it; nothing was done.\n", IsError: true),
            result);
        Assert.AreEqual((UnreadableWorkingFolder.Mine, UnreadableWorkingFolder.Beside), (folders.MineText, folders.BesideText));
    }

    [TestMethod]
    [DataRow("disk", "-n")]
    [DataRow("duplicates", "-a", "f", "f")]
    [DataRow("find", "-l")]
    [DataRow("list", "-l")]
    [DataRow("search", "folder")]
    public void CallTool_CommandThatOpensByBytesInSuchAFolder_DoesNotReadTheFolderBesideIt(string command, params string[] args)
    {
        using UnreadableWorkingFolder folders = new();

        SnipToolResult? result = Call(command, args);

        Assert.DoesNotContain("beside", result!.StandardOutput);
        Assert.DoesNotContain("not UTF-8", result.StandardError);
    }

    [TestMethod]
    public void CallTool_SearchInSuchAFolder_ReadsItsOwnFile()
    {
        using UnreadableWorkingFolder folders = new();

        SnipToolResult? result = Call("search", "folder", "f");

        Assert.AreEqual(new SnipToolResult(0, UnreadableWorkingFolder.Mine, string.Empty, IsError: false), result);
    }

    private SnipToolResult? Call(string command, params string[] arguments)
    {
        JsonElement call = JsonElement.Parse($$"""{"arguments":{{JsonSerializer.Serialize(arguments)}}}""");
        return new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects).CallTool("snip_" + command, call, TestContext.CancellationToken);
    }
}
