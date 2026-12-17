using System.Text;
using System.Text.Json;
using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Mcp;

[TestClass]
public sealed class SnipMcpHostTests
{
    public required TestContext TestContext { get; set; }

    [TestMethod]
    public async Task RunAsync_ToolsList_OffersEveryCommandAndEndsWithSuccess()
    {
        using MemoryStream input = new(Encoding.UTF8.GetBytes("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""" + "\n"));
        using MemoryStream output = new();
        using StringWriter error = new();

        int exitCode = await SnipMcpHost.RunAsync(input, output, error, TestContext.CancellationToken);

        JsonElement tools = JsonElement.Parse(output.ToArray()).GetProperty("result").GetProperty("tools");
        string[] expected = [.. CommandCatalogue.All.Select(command => $"snip_{command.Name}")];
        string?[] actual = [.. tools.EnumerateArray().Select(tool => tool.GetProperty("name").GetString())];
        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        CollectionAssert.AreEqual(expected, actual);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public async Task RunAsync_OutputCannotBeWritten_SaysSoAndReturnsStreamFailure()
    {
        using MemoryStream input = new(Encoding.UTF8.GetBytes("""{"jsonrpc":"2.0","id":1,"method":"ping"}""" + "\n"));
        using BrokenOutputStream output = new();
        using StringWriter error = new() { NewLine = "\n" };

        int exitCode = await SnipMcpHost.RunAsync(input, output, error, TestContext.CancellationToken);

        Assert.AreEqual(SnipMcpHost.StreamFailureExitCode, exitCode);
        Assert.AreEqual("snip-mcp: The pipe is broken.\n", error.ToString());
    }

    private sealed class BrokenOutputStream : MemoryStream
    {
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
            throw new IOException("The pipe is broken.");
    }
}
