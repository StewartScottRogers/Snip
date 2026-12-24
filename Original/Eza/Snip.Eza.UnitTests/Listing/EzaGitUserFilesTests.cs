namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaGitUserFilesTests
{
    private static readonly string Home = Path.GetFullPath("/home-of-nobody");
    private static readonly string SystemFile = Path.GetFullPath("/etc/gitconfig");

    [TestMethod]
    [DataRow("HOME")]
    [DataRow("USERPROFILE")]
    public void WithoutExcludes_HomeDirectory_HoldsBothUserFiles(string variable)
    {
        EzaGitUserFiles files = new(name => name == variable ? Home : null);

        CollectionAssert.AreEqual(
            new[] { SystemFile, Path.Join(Home, ".config", "git", "config"), Path.Join(Home, ".gitconfig") },
            files.WithoutExcludes.ConfigurationFiles.ToArray());
    }

    [TestMethod]
    public void WithoutExcludes_ConfigurationHome_ReplacesTheOneInTheHomeDirectory()
    {
        string configuration = Path.GetFullPath("/configuration");
        EzaGitUserFiles files = new(name => name == "XDG_CONFIG_HOME" ? configuration : null);

        CollectionAssert.AreEqual(new[] { SystemFile, Path.Join(configuration, "git", "config") }, files.WithoutExcludes.ConfigurationFiles.ToArray());
    }

    [TestMethod]
    public void WithoutExcludes_NoVariables_LeaveTheSystemsFile() =>
        CollectionAssert.AreEqual(new[] { SystemFile }, new EzaGitUserFiles(_ => null).WithoutExcludes.ConfigurationFiles.ToArray());
}
