namespace Snip.Api;

/// <summary>What one run changes in its environment variables ends with it (ADR-0282).</summary>
[TestClass]
public sealed class SnipClientRunIsolationTests
{
    [TestMethod]
    public async Task RunAsync_AfterADataProgramAssignedAVariable_NoCommandSeesIt()
    {
        string name = $"SNIP_TEST_{Guid.NewGuid():N}";
        SnipClient client = SnipClients.CreateDefault();

        SnipResult assigned = await client.RunAsync(["data", "-n", "put", $"end{{ENV[\"{name}\"] = \"x\"; print ENV[\"{name}\"]}}"]);
        SnipResult data = await client.RunAsync(["data", "-n", "put", $"end{{print ENV[\"{name}\"]}}"]);
        SnipResult json = await client.RunAsync(["json", "-n", $"env.{name}"]);

        Assert.AreEqual("x\n", assigned.StandardOutput);
        Assert.AreEqual("\n", data.StandardOutput);
        Assert.AreEqual("null", json.StandardOutput.TrimEnd());
    }
}
