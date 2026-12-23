using Snip.Eza.Metadata.Reading;
using Snip.Eza.Sorting;
using Snip.Eza.Tree;

namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaGitIgnoreSourceTests
{
    private static readonly FileSystemDirectorySource Disk = new(info => new SystemEntryMetadataReader().Read(info.FullName));

    [TestMethod]
    public void IsGitIgnored_LooksInTheDirectoryReadLast()
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        HandWrittenRepository.Create(root, "main");
        File.WriteAllText(Path.Join(root, ".gitignore"), "/src/main.rs\n");
        EzaGitRepositories repositories = new(Disk, _ => null, OperatingSystem.IsWindows());
        repositories.Add(root);
        EzaGitIgnoreSource source = new(Disk, repositories);

        EzaEntry file = source.ReadEntries(Path.Join(root, "src")).Single(entry => entry.Name == "main.rs");

        Assert.IsTrue(source.IsGitIgnored(file));
        source.ReadEntries(root);
        Assert.IsFalse(source.IsGitIgnored(file));
    }

    [TestMethod]
    public void IdentityOf_IsTheDisksIdentity()
    {
        using EzaFixture fixture = new();
        EzaGitIgnoreSource source = new(Disk, new EzaGitRepositories(Disk, _ => null, OperatingSystem.IsWindows()));

        Assert.AreEqual(Disk.IdentityOf(fixture.Root), source.IdentityOf(fixture.Root));
    }
}
