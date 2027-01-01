namespace Snip.Api;

/// <summary><c>snip diff</c> through the .NET API: the lines of both files come back as text, and standard input is the caller's.</summary>
[TestClass]
public sealed class SnipClientDiffTests
{
    [TestMethod]
    public async Task RunAsync_Diff_ComparesAFileWithTheGivenText()
    {
        string directory = Directory.CreateTempSubdirectory("snip-api-diff-").FullName;
        try
        {
            string old = Path.Combine(directory, "old");
            await File.WriteAllTextAsync(old, "caf\u00e9\n");

            SnipResult result = await SnipClients.CreateDefault().RunAsync(["diff", old, "-"], "cafe\n");

            Assert.AreEqual(new SnipResult(1, "1c1\n< caf\u00e9\n---\n> cafe\n", string.Empty), result);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
