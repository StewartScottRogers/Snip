using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Loop;

/// <summary>The gate is open here; Snip.Mcp.UnitTests, whose process closes it, shows the refusals.</summary>
[TestClass]
public sealed class FzfGatedProcessesTests
{
    public required TestContext TestContext { get; set; }

    [TestMethod]
    public async Task RunAsync_OpenGate_RunsTheCommand()
    {
        FzfProcessResult expected = new(3, default, default);
        ScriptedProcessRunner processes = new ScriptedProcessRunner().Respond(expected);
        FzfProcessRequest request = new(FzfCommandLine.Of("sh"));

        FzfProcessResult result = await new FzfGatedProcesses(processes).RunAsync(request, TestContext.CancellationToken);

        Assert.AreEqual(expected, result);
    }
}
