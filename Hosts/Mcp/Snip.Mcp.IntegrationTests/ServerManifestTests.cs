using System.Text.Json;

namespace Snip.Mcp;

/// <summary>Checks <c>.mcp/server.json</c>, which the MCP registry and NuGet read, against the project that packs it.</summary>
[TestClass]
public sealed class ServerManifestTests
{
    [TestMethod]
    [TestCategory("Integration")]
    public void ServerJson_Versions_EqualTheProjectVersion()
    {
        string projectVersion = typeof(Program).Assembly.GetName().Version!.ToString(fieldCount: 3);

        JsonElement manifest = JsonElement.Parse(File.ReadAllText(FindManifest()));

        Assert.AreEqual(projectVersion, manifest.GetProperty("version").GetString());
        Assert.AreEqual(projectVersion, manifest.GetProperty("packages")[0].GetProperty("version").GetString());
    }

    private static string FindManifest()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Snip.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.IsNotNull(directory, "The test does not run from inside the repository.");
        return Path.Combine(directory.FullName, "Hosts", "Mcp", "Snip.Mcp", ".mcp", "server.json");
    }
}
