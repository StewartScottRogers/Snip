namespace Snip.Api;

/// <summary>The arguments of the .NET API are no command line, so a wildcard in them is a name like any other; only the snip executable expands it on Windows (ADR-0399, ADR-0433).</summary>
[TestClass]
public sealed class SnipClientWildcardTests
{
    [TestMethod]
    public async Task RunAsync_DataWithAWildcard_TakesItAsAFileName()
    {
        string directory = Directory.CreateTempSubdirectory("snip-api-").FullName;
        try
        {
            string file = Path.Combine(directory, "in.dkvp");
            await File.WriteAllTextAsync(file, "a=1\n");
            string pattern = Path.Combine(directory, "*.dkvp");
            SnipClient client = SnipClients.CreateDefault();

            Assert.AreEqual(new SnipResult(0, "a=1\n", string.Empty), await client.RunAsync(["data", "cat", file]));
            SnipResult result = await client.RunAsync(["data", "cat", pattern]);
            SnipResult inPlace = await client.RunAsync(["data", "-I", "put", "$a=2", pattern]);

            Assert.AreEqual((1, string.Empty), (result.ExitCode, result.StandardOutput));
            StringAssert.StartsWith(result.StandardError, $"mlr: open {pattern}: ");
            Assert.AreEqual(1, inPlace.ExitCode);
            Assert.AreEqual("a=1\n", await File.ReadAllTextAsync(file));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task RunAsync_ViewWithAWildcard_TakesItAsAFileName()
    {
        string directory = Directory.CreateTempSubdirectory("snip-api-").FullName;
        try
        {
            string file = Path.Combine(directory, "a.txt");
            await File.WriteAllTextAsync(file, "a\n");
            string pattern = Path.Combine(directory, "*.txt");

            SnipResult result = await SnipClients.CreateDefault().RunAsync(["view", "--no-config", pattern, file]);

            Assert.AreEqual((1, "a\n"), (result.ExitCode, result.StandardOutput));
            StringAssert.Contains(result.StandardError, $"'{pattern}': ");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
