namespace Snip.Bat;

[TestClass]
public sealed class BatDirectoriesTests
{
    private static string Folder(Environment.SpecialFolder folder) => folder == Environment.SpecialFolder.ApplicationData ? "/roaming" : "/local";

    [TestMethod]
    public void Defaults_OnWindows_AreTheKnownFolders()
    {
        Assert.AreEqual(Path.Combine("/roaming", "bat"), BatDirectories.DefaultConfigDirectory(true, _ => null, Folder));
        Assert.AreEqual(Path.Combine("/local", "bat"), BatDirectories.DefaultCacheDirectory(true, _ => null, Folder));
    }

    [TestMethod]
    public void Defaults_ElsewhereWithAbsoluteXdgVariables_AreTheVariables()
    {
        Dictionary<string, string> variables = new() { ["XDG_CONFIG_HOME"] = "/xc", ["XDG_CACHE_HOME"] = "/xk", ["HOME"] = "/h" };

        Assert.AreEqual(Path.Combine("/xc", "bat"), BatDirectories.DefaultConfigDirectory(false, variables.GetValueOrDefault, Folder));
        Assert.AreEqual(Path.Combine("/xk", "bat"), BatDirectories.DefaultCacheDirectory(false, variables.GetValueOrDefault, Folder));
    }

    [TestMethod]
    public void Defaults_ElsewhereWithRelativeOrNoXdgVariables_AreInTheHomeDirectory()
    {
        Dictionary<string, string> variables = new() { ["XDG_CONFIG_HOME"] = "relative", ["HOME"] = "/h" };

        Assert.AreEqual(Path.Combine("/h", ".config", "bat"), BatDirectories.DefaultConfigDirectory(false, variables.GetValueOrDefault, Folder));
        Assert.AreEqual(Path.Combine("/h", ".cache", "bat"), BatDirectories.DefaultCacheDirectory(false, variables.GetValueOrDefault, Folder));
        Assert.AreEqual(Path.Combine(".cache", "bat"), BatDirectories.DefaultCacheDirectory(false, _ => null, Folder));
    }
}
