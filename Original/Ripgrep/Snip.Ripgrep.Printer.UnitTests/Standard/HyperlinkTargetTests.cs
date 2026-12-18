using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>Pins how <see cref="HyperlinkTarget"/> makes a printed path absolute, on files in a temporary directory.</summary>
[TestClass]
public sealed class HyperlinkTargetTests
{
    private string directory = null!;

    [TestInitialize]
    public void CreateDirectory() => directory = Directory.CreateTempSubdirectory("snip-rg-link-").FullName;

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(directory, recursive: true);

    [TestMethod]
    public void Resolve_OnWindows_MakesThePathAbsoluteWithoutTouchingTheFileSystem()
    {
        string missing = Path.Join(directory, "sub", "..", "missing.txt");

        string? resolved = HyperlinkTarget.Resolve(missing, isWindows: true);

        Assert.AreEqual(Path.Join(directory, "missing.txt"), resolved);
    }

    [TestMethod]
    public void Resolve_ElsewhereForAMissingPath_ReturnsNull() =>
        Assert.IsNull(HyperlinkTarget.Resolve(Path.Join(directory, "missing.txt"), isWindows: false));

    [TestMethod]
    public void Resolve_ElsewhereThroughALink_FollowsTheLink()
    {
        string real = Directory.CreateDirectory(Path.Join(directory, "real")).FullName;
        File.WriteAllText(Path.Join(real, "a.txt"), "hello\n");
        Directory.CreateSymbolicLink(Path.Join(directory, "link"), real);

        string? resolved = HyperlinkTarget.Resolve(Path.Join(directory, "link", "a.txt"), isWindows: false);

        Assert.AreEqual(Path.Join(Canonical(directory), "real", "a.txt"), resolved);
    }

    // The temporary directory may itself sit behind a link (macOS's /var is /private/var).
    private static string Canonical(string path) => HyperlinkTarget.Resolve(path, isWindows: false)!;
}
