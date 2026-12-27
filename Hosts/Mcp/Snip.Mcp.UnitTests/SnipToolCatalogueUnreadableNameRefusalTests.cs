using System.Text.Json;
using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary>The same refusal as on Linux and macOS, with the system and the working folder given, so that it is tested on every system.</summary>
[TestClass]
public sealed class SnipToolCatalogueUnreadableNameRefusalTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void CallTool_WorkingFolderThatIsNotUtf8_IsAnErrorThatSaysSo()
    {
        SnipToolCatalogue catalogue = new(CommandCatalogue.AllWithoutSideEffects) { Windows = false, WorkingDirectory = () => "/e/bad\uDCFF" };

        SnipToolResult? result = catalogue.CallTool("snip_view", JsonElement.Parse("""{"arguments":["f"]}"""), TestContext.CancellationToken);

        Assert.AreEqual(
            new SnipToolResult(SnipExitCodes.UsageError, string.Empty, "snip view: the working folder's path is not UTF-8, so the files of another folder could be taken for those in it; nothing was done." + Environment.NewLine, IsError: true),
            result);
    }
}
