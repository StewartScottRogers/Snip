namespace Snip.Api;

/// <summary><c>disk</c> without <c>-p</c> through the .NET API: the progress line is for a terminal alone (ADR-0414).</summary>
[TestClass]
public sealed class SnipClientDiskProgressTests
{
    [TestMethod]
    public async Task RunAsync_DiskWithoutNoProgress_ReturnsOnlyTheListing()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-api-");
        try
        {
            string config = Path.Join(directory.FullName, "empty.yaml");
            string scanned = directory.CreateSubdirectory("t").FullName;
            await File.WriteAllTextAsync(config, string.Empty);
            await File.WriteAllBytesAsync(Path.Join(scanned, "f"), new byte[10]);

            SnipResult result = await SnipClients.CreateDefault().RunAsync(["disk", "-na", "--no-prefix", "--config-file", config, scanned]);

            Assert.AreEqual((0, "         10 f\n", string.Empty), (result.ExitCode, result.StandardOutput, result.StandardError));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
