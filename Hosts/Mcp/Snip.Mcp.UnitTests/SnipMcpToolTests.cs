using System.Text.Json;
using Snip.Mcp.Protocol;

namespace Snip.Mcp;

[TestClass]
public sealed class SnipMcpToolTests
{
    public required TestContext TestContext { get; set; }

    [TestMethod]
    public void Properties_OfACatalogueTool_AreTheTools()
    {
        SnipToolCatalogue catalogue = new([new FakeCommand((_, _) => 0)]);
        SnipTool listed = catalogue.ListTools()[0];

        SnipMcpTool tool = new(listed, CreateRunner(catalogue));

        Assert.AreEqual(listed.Name, tool.Name);
        Assert.AreEqual(listed.Description, tool.Description);
        Assert.AreEqual(listed.InputSchema.GetRawText(), tool.InputSchema.GetRawText());
    }

    [TestMethod]
    public async Task CallAsync_CommandThatFails_ReturnsItsResultAsTextAndStructureWithoutErrorMark()
    {
        SnipMcpTool tool = CreateTool();

        McpToolResult result = await tool.CallAsync(JsonElement.Parse("""{"arguments":["a"]}"""), TestContext.CancellationToken);

        const string expected = """{"exitCode":1,"standardOutput":"ran a","standardError":""}""";
        Assert.IsFalse(result.IsError);
        Assert.AreEqual(expected, Assert.ContainsSingle(result.Content).Text);
        Assert.AreEqual(expected, result.StructuredContent?.GetRawText());
    }

    [TestMethod]
    public async Task CallAsync_ArgumentsOutsideTheSchema_IsMarkedAsAnError()
    {
        SnipMcpTool tool = CreateTool();

        McpToolResult result = await tool.CallAsync(JsonElement.Parse("""{"arguments":"a"}"""), TestContext.CancellationToken);

        Assert.IsTrue(result.IsError);
    }

    private static SnipMcpTool CreateTool()
    {
        SnipToolCatalogue catalogue = new(
        [
            new FakeCommand((_, invocation) =>
            {
                invocation.Output.Write("ran " + string.Join(' ', invocation.Arguments));
                return 1;
            }),
        ]);
        return new SnipMcpTool(catalogue.ListTools()[0], CreateRunner(catalogue));
    }

    private static CallWorkerRunner CreateRunner(SnipToolCatalogue catalogue) =>
        new(new CallMemoryBudget(() => CallMemoryBudget.MaximumShare, calls: 1), new ReadyCallWorkers(() => InProcessCallWorker.Serving(catalogue)), TimeProvider.System);
}
