namespace Snip.Fd.Output;

/// <summary>
/// Pins the text fd 10.5.2 printed on Windows (native separator '\') for the fixture holding
/// src/main.rs, src/sub/lib.rs, src/noext, docs/readme.md, data.json, .env and "my dir/a.tar.gz",
/// measured on 2026-12-16; the walk path of an implicit search path starts with "./".
/// </summary>
[TestClass]
public sealed class FdResultFormatterTests
{
    private static string Format(FdOutputSettings settings, string path, bool isDirectory = false) =>
        new FdResultFormatter(settings).FormatResult(path, isDirectory);

    private static FdOutputSettings Windows(bool strip = true, bool nullSeparator = false, string? pathSeparator = null, string? format = null) =>
        new('\\', pathSeparator, nullSeparator, strip, format is null ? null : FdFormatTemplate.Parse(format));

    [TestMethod]
    public void FormatResult_DefaultFile_StripsCurrentDirectoryAndEndsInNewline()
    {
        string text = Format(Windows(), "./src\\main.rs");

        Assert.AreEqual("src\\main.rs\n", text);
    }

    [TestMethod]
    public void FormatResult_DefaultDirectory_EndsInNativeSeparator()
    {
        string text = Format(Windows(), "./src\\sub", isDirectory: true);

        Assert.AreEqual("src\\sub\\\n", text);
    }

    [TestMethod]
    public void FormatResult_NullSeparator_KeepsCurrentDirectoryAndEndsInNul()
    {
        FdOutputSettings settings = Windows(strip: false, nullSeparator: true);

        Assert.AreEqual("./src\\main.rs\0", Format(settings, "./src\\main.rs"));
        Assert.AreEqual("./src\\sub\\\0", Format(settings, "./src\\sub", isDirectory: true));
    }

    [TestMethod]
    public void FormatResult_ExplicitSearchPathWithSlash_KeepsTheSlashAndAddsNativeSeparator()
    {
        string text = Format(Windows(strip: false), "src/sub", isDirectory: true);

        Assert.AreEqual("src/sub\\\n", text);
    }

    [TestMethod]
    public void FormatResult_AbsolutePath_PrintsItAsItIs()
    {
        FdOutputSettings settings = Windows();

        Assert.AreEqual("C:\\Temp\\fx\\src\\main.rs\n", Format(settings, "C:\\Temp\\fx\\src\\main.rs"));
        Assert.AreEqual("C:\\Temp\\fx\\src\\sub\\\n", Format(settings, "C:\\Temp\\fx\\src\\sub", isDirectory: true));
    }

    [TestMethod]
    public void FormatResult_PathSeparator_ReplacesNativeSeparatorsOnly()
    {
        Assert.AreEqual("srcXsubXlib.rs\n", Format(Windows(pathSeparator: "X"), "./src\\sub\\lib.rs"));
        Assert.AreEqual("src/subX\n", Format(Windows(strip: false, pathSeparator: "X"), "src/sub", isDirectory: true));
        Assert.AreEqual("./srcXmain.rs\0", Format(Windows(strip: false, nullSeparator: true, pathSeparator: "X"), "./src\\main.rs"));
        Assert.AreEqual("srcsublib.rs\n", Format(Windows(pathSeparator: string.Empty), "./src\\sub\\lib.rs"));
    }

    [TestMethod]
    public void FormatResult_FormatEveryPlaceholder_PrintsEachPart()
    {
        FdOutputSettings settings = Windows(format: "{} | {/} | {//} | {.} | {/.}");

        Assert.AreEqual("my dir\\a.tar.gz | a.tar.gz | my dir | my dir\\a.tar | a.tar\n", Format(settings, "./my dir\\a.tar.gz"));
        Assert.AreEqual("src\\sub | sub | src | src\\sub | sub\n", Format(settings, "./src\\sub", isDirectory: true));
        Assert.AreEqual("docs | docs | . | docs | docs\n", Format(settings, "./docs", isDirectory: true));
    }

    [TestMethod]
    public void FormatResult_FormatWithNullSeparator_KeepsCurrentDirectoryExceptInPathWithoutExtension()
    {
        FdOutputSettings settings = Windows(strip: false, nullSeparator: true, format: "{.}|{//}|{/}");

        string text = Format(settings, "./src\\main.rs");

        Assert.AreEqual("src\\main|./src|main.rs\0", text);
    }

    [TestMethod]
    public void FormatResult_FormatWithPathSeparator_ReplacesSeparatorsInPlaceholders()
    {
        string text = Format(Windows(pathSeparator: "X", format: "{} {//} {.}"), "./src\\sub\\lib.rs");

        Assert.AreEqual("srcXsubXlib.rs srcXsub srcXsubXlib\n", text);
    }

    [TestMethod]
    public void FormatResult_FormatParentOfTopLevelFile_PrintsDot()
    {
        Assert.AreEqual("[.]\n", Format(Windows(format: "[{//}]"), "./data.json"));
        Assert.AreEqual("[.]\0", Format(Windows(strip: false, nullSeparator: true, format: "[{//}]"), "./data.json"));
    }

    [TestMethod]
    public void FormatResult_FormatOfAbsolutePath_PrintsAbsoluteParts()
    {
        string text = Format(Windows(format: "{} | {//}"), "C:\\Temp\\fx\\src\\main.rs");

        Assert.AreEqual("C:\\Temp\\fx\\src\\main.rs | C:\\Temp\\fx\\src\n", text);
    }

    [TestMethod]
    public void FormatResult_FormatOfHiddenAndExtensionlessFiles_KeepsWholeNames()
    {
        Assert.AreEqual(".env .env .env .\n", Format(Windows(format: "{} {.} {/.} {//}"), "./.env"));
        Assert.AreEqual("src\\noext noext\n", Format(Windows(format: "{.} {/.}"), "./src\\noext"));
    }

    [TestMethod]
    public void FormatResult_SlashNativeSeparator_PrintsSlashes()
    {
        FdOutputSettings settings = new('/', null, false, true, null);

        Assert.AreEqual("src/main.rs\n", Format(settings, "./src/main.rs"));
        Assert.AreEqual("src/sub/\n", Format(settings, "./src/sub", isDirectory: true));
    }
}
