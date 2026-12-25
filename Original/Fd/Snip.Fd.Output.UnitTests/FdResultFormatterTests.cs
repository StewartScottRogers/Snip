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
    public void FormatResult_NameStartingWithADash_KeepsCurrentDirectory()
    {
        // fd 10.5.2, in a directory holding "-f" and "-d\g": a program given the line cannot take it for an option.
        Assert.AreEqual("./-f\n", Format(Windows(), "./-f"));
        Assert.AreEqual("./-d\\\n", Format(Windows(), "./-d", isDirectory: true));
        Assert.AreEqual("./-d\\g\n", Format(Windows(), "./-d\\g"));
    }

    [TestMethod]
    public void FormatResult_FormatOfANameStartingWithADash_KeepsCurrentDirectoryOnlyInTheWholePathAndItsParent()
    {
        FdOutputSettings settings = Windows(format: "{}|{/}|{//}|{.}|{/.}");

        Assert.AreEqual("./-r.txt|-r.txt|.|-r|-r\n", Format(settings, "./-r.txt"));
        Assert.AreEqual("./-d\\g|g|./-d|-d\\g|g\n", Format(settings, "./-d\\g"));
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

    private const string Escape = "\u001b";

    private static string Coloured(FdOutputSettings settings, FdColourTable colours, string path, bool isDirectory = false, bool isExecutable = false) =>
        new FdResultFormatter(settings, colours).FormatResult(path, isDirectory, colours.StyleFor(new ColouredEntry(path.Split('/', '\\')[^1], isDirectory ? FdFileKind.Directory : FdFileKind.File) { Mode = isExecutable ? 0x1ED : 0x1A4 }));

    private static string Paint(string style, string text) => Escape + "[" + style + "m" + text + Escape + "[0m";

    [TestMethod]
    public void FormatResult_FdDefaultColours_PaintsParentNameAndTrailingSeparator()
    {
        FdColourTable colours = FdColourTable.FdDefault;

        Assert.AreEqual(Paint("38;5;81", "src\\") + Paint("38;5;48", "main.rs") + "\n", Coloured(Windows(), colours, "./src\\main.rs"));
        Assert.AreEqual(Paint("38;5;81", "src\\") + Paint("38;5;81", "sub") + Paint("38;5;81", "\\") + "\n", Coloured(Windows(), colours, "./src\\sub", isDirectory: true));
        Assert.AreEqual(Paint("38;5;81", "src") + Paint("38;5;81", "\\") + "\n", Coloured(Windows(), colours, "./src", isDirectory: true));
        Assert.AreEqual(Paint("1;38;5;203", "run.exe") + "\n", Coloured(Windows(), colours, "./run.exe"));
        Assert.AreEqual("noext\n", Coloured(Windows(), colours, "./noext"));
    }

    [TestMethod]
    public void FormatResult_ColouredNameBelowABareDrive_PaintsTheDriveAsParent()
    {
        Assert.AreEqual(Paint("38;5;81", "Z:") + "noext\n", Coloured(Windows(), FdColourTable.FdDefault, "Z:noext"));
        Assert.AreEqual(Paint("38;5;81", "Z:sub\\") + "noext\n", Coloured(Windows(), FdColourTable.FdDefault, "Z:sub\\noext"));
    }

    [TestMethod]
    public void FormatResult_FdDefaultColoursExecutable_TakesEx()
    {
        FdOutputSettings unix = new('/', null, false, true, null);

        Assert.AreEqual(Paint("38;5;81", "bin/") + Paint("1;38;5;203", "build.sh") + "\n", Coloured(unix, FdColourTable.FdDefault, "./bin/build.sh", isExecutable: true));
    }

    [TestMethod]
    public void FormatResult_ColouredNullSeparator_PaintsCurrentDirectoryAsParent()
    {
        FdOutputSettings settings = Windows(strip: false, nullSeparator: true);

        Assert.AreEqual(Paint("38;5;81", "./") + "noext\0", Coloured(settings, FdColourTable.FdDefault, "./noext"));
        Assert.AreEqual(Paint("38;5;81", "./src\\") + Paint("38;5;81", "sub") + Paint("38;5;81", "\\") + "\0", Coloured(settings, FdColourTable.FdDefault, "./src\\sub", isDirectory: true));
    }

    [TestMethod]
    public void FormatResult_ColouredPathSeparator_ReplacesSeparatorsInsidePaint()
    {
        Assert.AreEqual(Paint("38;5;81", "src/") + Paint("38;5;81", "sub") + Paint("38;5;81", "/") + "\n", Coloured(Windows(pathSeparator: "/"), FdColourTable.FdDefault, "./src\\sub", isDirectory: true));
    }

    [TestMethod]
    public void FormatResult_ColouredFormat_PrintsTemplatePlain()
    {
        Assert.AreEqual("main.rs\n", Coloured(Windows(format: "{/}"), FdColourTable.FdDefault, "./src\\main.rs"));
    }

    [TestMethod]
    public void FormatResult_GivenLsColors_PaintsWithThem()
    {
        FdColourTable colours = FdColourTable.FromLsColors("di=01;34:ex=01;32:*.rs=0;33:*.json=4:fi=35:*.tar.gz=31:*.gz=36");

        Assert.AreEqual(Paint("1;34", "src\\") + Paint("33", "main.rs") + "\n", Coloured(Windows(), colours, "./src\\main.rs"));
        Assert.AreEqual(Paint("1;34", "src\\") + Paint("1;34", "sub") + Paint("1;34", "\\") + "\n", Coloured(Windows(), colours, "./src\\sub", isDirectory: true));
        Assert.AreEqual(Paint("35", "run.exe") + "\n", Coloured(Windows(), colours, "./run.exe"));
        Assert.AreEqual(Paint("36", "a.tar.gz") + "\n", Coloured(Windows(), colours, "./a.tar.gz"));
        Assert.AreEqual(Paint("4", "data.json") + "\n", Coloured(Windows(), colours, "./data.json"));
    }

    [TestMethod]
    public void FormatResult_LsColorsWithPlainDirectoryAndFile_PrintsPlain()
    {
        FdColourTable colours = FdColourTable.FromLsColors("di=:fi=0");

        Assert.AreEqual("src\\main.rs\n", Coloured(Windows(), colours, "./src\\main.rs"));
        Assert.AreEqual("src\\sub\\\n", Coloured(Windows(), colours, "./src\\sub", isDirectory: true));
    }

    [TestMethod]
    public void FormatResult_LinkStyle_PaintsTheNameWithItAndTheParentAsADirectory()
    {
        FdResultFormatter formatter = new(Windows(), FdColourTable.FdDefault);

        Assert.AreEqual(Paint("38;5;81", "src\\") + Paint("38;5;203", "link") + "\n", formatter.FormatResult("./src\\link", isDirectory: false, "38;5;203"));
    }

    [TestMethod]
    public void FormatResult_AtATerminal_EscapesInvisibleCharactersInTheParentAndTheName()
    {
        const string Path = "./d\u001b\\n\u202E";
        FdOutputSettings terminal = Windows() with { EscapesInvisibleCharacters = true };

        Assert.AreEqual("d\\x1B\\n\\u{202E}\\\n", Format(terminal, Path, isDirectory: true));
        Assert.AreEqual(Paint("38;5;81", "d\\x1B\\") + "n\\u{202E}\n", Coloured(terminal, FdColourTable.FdDefault, Path));
        Assert.AreEqual("n\\u{202E}\n", Format(Windows(format: "{/}") with { EscapesInvisibleCharacters = true }, Path));
        Assert.AreEqual("d\u001b\\n\u202E\n", Format(Windows(), Path));
    }
}
