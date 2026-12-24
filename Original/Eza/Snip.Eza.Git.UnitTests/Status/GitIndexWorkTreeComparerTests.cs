using Snip.Eza.Git.Index;

namespace Snip.Eza.Git.Status;

[TestClass]
public sealed class GitIndexWorkTreeComparerTests
{
    // On Linux and macOS a directory lists a file whose name is not UTF-8, and .NET then finds none by that name.
    [TestMethod]
    public void Compare_FileThatWasListedButCannotBeReached_IsUnmodified()
    {
        GitIndexEntry entry = new("f", 0, 0x81A4, new string('0', 40), 1, 0, 0);
        GitIndexWorkTreeComparer comparer = new(comparesExecutableBit: false, hasLinks: true);

        Assert.AreEqual(GitStatusCode.Unmodified, comparer.Compare(entry, new FileInfo(Path.Join(Path.GetTempPath(), Guid.NewGuid().ToString("N")))));
    }
}
