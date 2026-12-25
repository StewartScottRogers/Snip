namespace Snip.Api;

/// <summary><c>find -S</c> through the .NET API.</summary>
[TestClass]
public sealed class SnipClientFindSizeTests
{
    [TestMethod]
    public async Task RunAsync_FindWithSize_ListsOnlyFilesOfThatSize()
    {
        string directory = Directory.CreateTempSubdirectory("snip-api-").FullName;
        try
        {
            await File.WriteAllBytesAsync(Path.Join(directory, "small"), new byte[999]);
            await File.WriteAllBytesAsync(Path.Join(directory, "large"), new byte[1000]);

            SnipResult result = await SnipClients.CreateDefault().RunAsync(["find", "-S", "-999b", "--path-separator", Path.DirectorySeparatorChar.ToString(), ".", directory]);

            Assert.AreEqual(new SnipResult(0, Path.Join(directory, "small") + "\n", string.Empty), result);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
