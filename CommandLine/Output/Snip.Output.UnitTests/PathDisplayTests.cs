namespace Snip.Output.UnitTests;

/// <summary>
/// Pins fd 10.5.2's path display, measured on Windows on 2026-12-16 (ADR-0017, ADR-0021): each
/// platform's answer is pinned by passing its native separator, so the tests run anywhere.
/// </summary>
[TestClass]
public sealed class PathDisplayTests
{
    [TestMethod]
    [DataRow(PathDisplay.ImplicitSearchPath, "src\\a.rs", '\\', "./src\\a.rs")]
    [DataRow("src", "a.rs", '\\', "src\\a.rs")]
    [DataRow("src/", "a.rs", '\\', "src/a.rs")]
    [DataRow("./src", "a.rs", '\\', "./src\\a.rs")]
    [DataRow("src\\", "a.rs", '\\', "src\\a.rs")]
    [DataRow("src", "sub/a.rs", '/', "src/sub/a.rs")]
    [DataRow("", "a.rs", '/', "a.rs")]
    public void Join_SearchAndRelativePath_JoinsAsPathJoinDoes(string searchPath, string relativePath, char nativeSeparator, string expected)
    {
        string joined = PathDisplay.Join(searchPath, relativePath, nativeSeparator);

        Assert.AreEqual(expected, joined);
    }

    [TestMethod]
    [DataRow("./src\\a.rs", '\\', "src\\a.rs")]
    [DataRow(".\\src\\a.rs", '\\', "src\\a.rs")]
    [DataRow(".\\src/a.rs", '/', ".\\src/a.rs")]
    [DataRow(".//src/a.rs", '/', "src/a.rs")]
    [DataRow("./", '/', "")]
    [DataRow("..", '/', "..")]
    [DataRow(".a/b", '/', ".a/b")]
    [DataRow(".", '/', ".")]
    public void StripCurrentDirectoryPrefix_Path_RemovesOnlyALeadingDotComponent(string path, char nativeSeparator, string expected)
    {
        string stripped = PathDisplay.StripCurrentDirectoryPrefix(path, nativeSeparator);

        Assert.AreEqual(expected, stripped);
    }

    [TestMethod]
    [DataRow("./src\\a.rs", false, '\\', true, null, "src\\a.rs")]
    [DataRow("./src", true, '\\', true, null, "src\\")]
    [DataRow("./src\\a.rs", false, '\\', false, null, "./src\\a.rs")]
    [DataRow("src/sub\\a.rs", false, '\\', false, "/", "src/sub/a.rs")]
    [DataRow("src/sub\\lib", true, '\\', false, "|", "src/sub|lib|")]
    [DataRow("./src/a.rs", false, '/', true, null, "src/a.rs")]
    [DataRow("./src", true, '/', true, null, "src/")]
    [DataRow("src/sub", true, '/', false, "\\", "src\\sub\\")]
    public void Display_WalkPath_ShowsItAsFdDoes(string walkPath, bool isDirectory, char nativeSeparator, bool strip, string? pathSeparator, string expected)
    {
        PathDisplaySettings settings = new(nativeSeparator, strip, pathSeparator);

        string shown = PathDisplay.Display(walkPath, isDirectory, settings);

        Assert.AreEqual(expected, shown);
    }

    [TestMethod]
    [DataRow(null, "\\")]
    [DataRow("/", "/")]
    public void ActiveSeparator_Settings_IsTheOverrideOrTheNativeSeparator(string? pathSeparator, string expected)
    {
        PathDisplaySettings settings = new('\\', false, pathSeparator);

        string active = settings.ActiveSeparator;

        Assert.AreEqual(expected, active);
    }

    [TestMethod]
    public void Arguments_Null_Throw()
    {
        PathDisplaySettings settings = new('/', false, null);

        Assert.ThrowsExactly<ArgumentNullException>(() => PathDisplay.Join(null!, "a", '/'));
        Assert.ThrowsExactly<ArgumentNullException>(() => PathDisplay.Join("a", null!, '/'));
        Assert.ThrowsExactly<ArgumentNullException>(() => PathDisplay.Display(null!, false, settings));
        Assert.ThrowsExactly<ArgumentNullException>(() => PathDisplay.Display("a", false, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => PathDisplay.StripCurrentDirectoryPrefix(null!, '/'));
    }
}
