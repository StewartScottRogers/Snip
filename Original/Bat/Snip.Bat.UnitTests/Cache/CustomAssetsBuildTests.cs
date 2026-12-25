using System.Text;
using Snip.Bat.UserFiles;
using Snip.SideEffects;

namespace Snip.Bat.Cache;

/// <summary><c>cache --build</c> and <c>--clear</c> over a temporary directory. The messages are those the pinned bat 0.27.0 (Windows x64) printed
/// for the same files, measured 2026-12-23, with Snip's one file in the place of bat's three.</summary>
[TestClass]
public sealed class CustomAssetsBuildTests
{
    private const string Cleared = "Clearing theme set cache ... {0}\nClearing syntax set cache ... {0}\nClearing metadata file ... {0}\n";

    [TestMethod]
    public void Build_SyntaxAndTheme_WritesTheCacheAndSaysSo()
    {
        using AssetsDirectory directory = new();
        directory.WriteSources();

        BatRunResult result = directory.System.Run("cache", "--build");

        Assert.AreEqual(new BatRunResult(0, directory.Written, string.Empty), result);
        CollectionAssert.AreEqual(new[] { directory.CacheFile }, Directory.GetFileSystemEntries(directory.Cache));
    }

    [TestMethod]
    public void Build_NoSourceDirectories_SaysSoAndWritesAnEmptyCache()
    {
        using AssetsDirectory directory = new();

        BatRunResult result = directory.System.Run("cache", "--build");

        Assert.AreEqual(
            new BatRunResult(0, $"No themes were found in '{Path.Combine(directory.Config, "themes")}', using the default set\nNo syntaxes were found in '{Path.Combine(directory.Config, "syntaxes")}', using the default set.\n{directory.Written}", string.Empty),
            result);
        Assert.AreEqual(new BatTestSystem().Run("--list-themes").Output, directory.System.Run("--list-themes").Output);
    }

    [TestMethod]
    public void Build_FilesInTheDirectoriesPlaces_FindsNothingAndSaysNothingOfIt()
    {
        using AssetsDirectory directory = new();
        directory.Write("config/themes", "x");
        directory.Write("config/syntaxes", "x");

        Assert.AreEqual(new BatRunResult(0, directory.Written, string.Empty), directory.System.Run("cache", "--build"));
    }

    [TestMethod]
    public void Build_SourceAndTarget_ReadsAndWritesThereAlone()
    {
        using AssetsDirectory directory = new();
        directory.WriteSources();
        string source = Path.Combine(directory.Root, "other");
        string target = Path.Combine(directory.Root, "deep", "target");
        directory.Write("other/themes/Second.tmTheme", AssetsDirectory.Theme("#040506"));
        directory.Write("other/syntaxes/Foo.sublime-syntax", AssetsDirectory.FooSyntax);

        BatRunResult result = directory.System.Run("cache", "--build", "--source", source, "--target", target);

        Assert.AreEqual(new BatRunResult(0, directory.Written.Replace(directory.Cache, target, StringComparison.Ordinal), string.Empty), result);
        Assert.IsFalse(Directory.Exists(directory.Cache));
        directory.System.Variables["BAT_CACHE_PATH"] = target;
        string themes = directory.System.Run("--list-themes").Output;
        StringAssert.Contains(themes, "\nSecond\n");
        Assert.DoesNotContain("Mine", themes);
    }

    // The three kinds of reference, one of them twice, and one in a context inside another; an include and an embed are not reported.
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Build_ReferencesToNothing_AreListedInOrdinalOrder(bool blank)
    {
        using AssetsDirectory directory = new();
        directory.Write("config/syntaxes/Foo.sublime-syntax", """
            name: Foo
            scope: source.foo
            contexts:
              main:
                - match: a
                  push: nope
                - match: b
                  set: nope
                - match: c
                  push: [scope:a.b#c, scope:a.b, other, scope:source.foo, scope:source.foo#nope]
                - match: d
                  push:
                    - match: e
                      push: Missing.sublime-syntax
                    - match: e
                      push: Foo.sublime-syntax#x
                  with_prototype:
                    - match: f
                      set: Foo.sublime-syntax
                - match: g
                  embed: scope:no.such
                  escape: h
                - match: i
                  pop: true
                - include: scope:no.such
              other: []
            """);
        directory.Write("config/themes/x.txt", "x");

        BatRunResult result = directory.System.Run(["cache", "--build", .. blank ? ["--blank"] : Array.Empty<string>()]);

        const string Start = "- Syntax 'Foo' with scope 'source.foo' has unresolved context reference ";
        Assert.AreEqual(
            new BatRunResult(
                0,
                "Some referenced contexts could not be found!\n"
                + Start + "ByScope { scope: <a.b>, sub_context: None, with_escape: false }\n"
                + Start + "ByScope { scope: <a.b>, sub_context: Some(\"c\"), with_escape: false }\n"
                + Start + "ByScope { scope: <source.foo>, sub_context: Some(\"nope\"), with_escape: false }\n"
                + Start + "File { name: \"Foo\", sub_context: Some(\"x\"), with_escape: false }\n"
                + Start + "File { name: \"Missing\", sub_context: None, with_escape: false }\n"
                + Start + "Named(\"nope\")\n"
                + directory.Written,
                string.Empty),
            result);
    }

    [TestMethod]
    [DataRow("x", "Invalid syntax theme settings")]
    [DataRow("<plist><string>x</string></plist>", "Invalid syntax theme")]
    [DataRow(null, "stream did not contain valid UTF-8")]
    public void Build_BadTheme_SaysWhyAndKeepsTheThemesTheDiskGivesBeforeItAlone(string? text, string reason)
    {
        BatTestSystem system = new();
        AddTheme(system, "Z.tmTheme", AssetsDirectory.Theme("#010203"));
        system.UserFiles.Files[ThemePath("N.TMTHEME")] = text is null ? [0xff] : Encoding.UTF8.GetBytes(text);
        AddTheme(system, "A.tmTheme", AssetsDirectory.Theme("#010203"));

        BatRunResult result = system.Run("cache", "--build", "--source", "/s", "--target", "/t");

        Assert.AreEqual(0, result.ExitCode);
        StringAssert.StartsWith(result.Output, $"Failed to load one or more themes from '{Path.Combine("/s", "themes")}' (reason: '{reason}')\n");
        CollectionAssert.AreEqual(new[] { "Z" }, BuiltThemes(system).Select(theme => theme.Name).ToArray());
    }

    // As bat 0.27.0, measured: the cache is written all the same, and the themes it held are gone.
    [TestMethod]
    public void Build_BadThemeThatTheDiskGivesFirst_ReplacesTheOldCacheWithOneWithoutThemes()
    {
        BatTestSystem system = new();
        AddTheme(system, "A.tmTheme", AssetsDirectory.Theme("#010203"));
        _ = system.Run("cache", "--build", "--source", "/s", "--target", "/t");
        Assert.HasCount(1, BuiltThemes(system));
        _ = system.UserFiles.Files.Remove(ThemePath("A.tmTheme"));
        AddTheme(system, "Z.tmTheme", "x");
        AddTheme(system, "B.tmTheme", AssetsDirectory.Theme("#010203"));

        BatRunResult result = system.Run("cache", "--build", "--source", "/s", "--target", "/t");

        Assert.AreEqual(0, result.ExitCode);
        Assert.IsEmpty(BuiltThemes(system));
    }

    [TestMethod]
    public void Build_TwoThemesOfOneName_KeepsTheOneTheDiskGivesLast()
    {
        BatTestSystem system = new();
        AddTheme(system, Path.Combine("two", "A.tmTheme"), AssetsDirectory.Theme("#020202"));
        AddTheme(system, Path.Combine("one", "A.tmTheme"), AssetsDirectory.Theme("#010101"));

        _ = system.Run("cache", "--build", "--source", "/s", "--target", "/t");

        Assert.AreEqual(AssetsDirectory.Theme("#010101"), BuiltThemes(system).Single().Text);
    }

    [TestMethod]
    public void Build_BadSyntax_FailsAndLeavesTheOldCache()
    {
        using AssetsDirectory directory = new();
        directory.WriteSources();
        _ = directory.System.Run("cache", "--build");
        string bad = directory.Write("config/syntaxes/sub/x.sublime-syntax", "name: x\n");
        string[] before = directory.Contents();

        BatRunResult result = directory.System.Run("cache", "--build");

        Assert.AreEqual(new BatRunResult(1, string.Empty, $"{BatRunResult.ErrorPrefix}{bad}: line 1: the syntax definition has no 'scope' key\n"), result);
        CollectionAssert.AreEqual(before, directory.Contents());
        StringAssert.Contains(directory.System.Run("--list-languages").Output, "\nFoo:foo\n");
    }

    [TestMethod]
    [DataRow("name: \"a\\eb\"")]
    [DataRow("name: a\nfile_extensions: [\"a\\eb\"]")]
    public void Build_SyntaxThatWouldPrintAControlCharacter_IsRefused(string keys)
    {
        using AssetsDirectory directory = new();
        string path = directory.Write("config/syntaxes/x.sublime-syntax", keys + "\nscope: a\ncontexts:\n  main: []\n");

        Assert.AreEqual(
            new BatRunResult(1, $"No themes were found in '{Path.Combine(directory.Config, "themes")}', using the default set\n", $"{BatRunResult.ErrorPrefix}{path}: line 1: the name or a file extension holds a control character\n"),
            directory.System.Run("cache", "--build"));
    }

    [TestMethod]
    public void Build_SyntaxThatIsNotUtf8OrTooLarge_IsRefused()
    {
        using AssetsDirectory directory = new();
        string path = directory.Write("config/syntaxes/x.sublime-syntax", string.Empty);

        File.WriteAllBytes(path, [0xff]);
        Assert.AreEqual($"{BatRunResult.ErrorPrefix}{path}: error reading a file: stream did not contain valid UTF-8\n", directory.System.Run("cache", "--build").Error);
        File.WriteAllBytes(path, new byte[(2 * 1024 * 1024) + 1]);
        Assert.AreEqual($"{BatRunResult.ErrorPrefix}{path}: error reading a file: the file is larger than 2097152 bytes\n", directory.System.Run("cache", "--build").Error);
        Assert.IsFalse(Directory.Exists(directory.Cache));
    }

    [TestMethod]
    public void Build_FoldersThatGoTooDeep_FailForSyntaxesAndAreReportedForThemes()
    {
        using AssetsDirectory directory = new();
        string deep = string.Join(Path.DirectorySeparatorChar, Enumerable.Repeat("d", 33));
        _ = Directory.CreateDirectory(Path.Combine(directory.Config, "themes", deep));

        BatRunResult themes = directory.System.Run("cache", "--build");
        _ = Directory.CreateDirectory(Path.Combine(directory.Config, "syntaxes", deep));
        BatRunResult syntaxes = directory.System.Run("cache", "--build");

        Assert.AreEqual(0, themes.ExitCode);
        StringAssert.Contains(themes.Output, "is more than 32 directories down, or a link leads back up')\n");
        Assert.AreEqual(1, syntaxes.ExitCode);
        StringAssert.EndsWith(syntaxes.Error, "is more than 32 directories down, or a link leads back up\n");
    }

    [TestMethod]
    public void Build_SourcesThatComeToTooMuch_AreRefused()
    {
        BatTestSystem system = new();
        byte[] large = [.. Encoding.UTF8.GetBytes(AssetsDirectory.FooSyntax + "\n"), .. Enumerable.Repeat((byte)'#', 2_000_000)];
        foreach (int number in Enumerable.Range(1, 9))
        {
            system.UserFiles.Files[Path.Combine("/s", "syntaxes") + Path.DirectorySeparatorChar + number + ".sublime-syntax"] = large;
        }

        BatRunResult result = system.Run("cache", "--build", "--source", "/s");

        StringAssert.EndsWith(result.Error, "9.sublime-syntax: error reading a file: the syntaxes and themes come to more than 16777216 characters\n");
        Assert.IsEmpty(system.UserFiles.Changes);
    }

    // Only a system other than Windows has such names on disk.
    [TestMethod]
    public void Build_ThemeWithAControlCharacterInItsName_IsLeftOut()
    {
        BatTestSystem system = new();
        system.UserFiles.Files[Path.Combine("/s", "themes") + Path.DirectorySeparatorChar + "a\u001bb.tmTheme"] = Encoding.UTF8.GetBytes(AssetsDirectory.Theme("#010203"));

        BatRunResult result = system.Run("cache", "--build", "--source", "/s", "--target", "/t");

        StringAssert.Contains(result.Output, " (reason: 'the name of a theme holds a control character')\n");
        Assert.IsEmpty(CustomAssetsFormat.Read(system.UserFiles.Files[Path.Combine("/t", "snip-assets.bin")])!.Themes);
    }

    [TestMethod]
    public void Build_ThemeThatCannotBeRead_SaysWhy()
    {
        BatTestSystem system = new();
        string theme = Path.Combine("/s", "themes") + Path.DirectorySeparatorChar + "a.tmTheme";
        FailingReads files = new(system.UserFiles);
        system.UserFiles.Files[theme] = [];

        StringWriter progress = new();
        new CustomAssetsBuilder(files, progress).Build("/s", "/t", blank: false);

        StringAssert.Contains(progress.ToString(), "(reason: 'Permission denied (os error 13)')\n");
    }

    [TestMethod]
    public void Build_DirectoryThatCannotBeWritten_FailsAfterStartingTheFirstLine()
    {
        using AssetsDirectory directory = new();
        directory.WriteSources();
        directory.Write("cache", "a file");

        BatRunResult result = directory.System.Run("cache", "--build");

        Assert.AreEqual(new BatRunResult(1, $"Writing theme set to {directory.CacheFile} ... ", $"{BatRunResult.ErrorPrefix}Could not save theme set to {directory.CacheFile}\n"), result);
        Assert.AreEqual("a file", File.ReadAllText(directory.Cache));
    }

    [TestMethod]
    public void Build_ThatFailsAtTheLastStep_DeletesWhatItWroteAndKeepsTheOldCache()
    {
        BatTestSystem system = new();
        string cache = Path.Combine("/t", "snip-assets.bin");
        FailingMoves files = new(system.UserFiles);
        byte[] old = CustomAssetsFormat.Write(new CustomAssets(false, [], []));
        system.UserFiles.Files[cache] = old;

        BatErrorException failed = Assert.ThrowsExactly<BatErrorException>(() => new CustomAssetsBuilder(files, TextWriter.Null).Build("/s", "/t", blank: false));

        Assert.AreEqual($"Could not save metadata to {cache}", failed.Message);
        CollectionAssert.AreEqual(new[] { cache }, system.UserFiles.Files.Keys.ToArray());
        Assert.AreSame(old, system.UserFiles.Files[cache]);
    }

    [TestMethod]
    public void BuildAndClear_TargetThatNoDirectoryCanHave_FailOrFindNothing()
    {
        using AssetsDirectory directory = new();

        Assert.AreEqual(1, directory.System.Run("cache", "--build", "--target", "a\0b").ExitCode);
        Assert.AreEqual(new BatRunResult(0, string.Format(null, Cleared, "skipped (not present)"), string.Empty), directory.System.Run("cache", "--clear", "--target", "a\0b"));
    }

    [TestMethod]
    [DataRow("another program's")]
    [DataRow("")]
    public void BuildAndClear_AnotherProgramsFileOfTheName_LeaveIt(string text)
    {
        using AssetsDirectory directory = new();
        directory.WriteSources();
        directory.Write("cache/snip-assets.bin", text);
        string[] before = directory.Contents();

        BatRunResult built = directory.System.Run("cache", "--build");
        BatRunResult cleared = directory.System.Run("cache", "--clear");

        Assert.AreEqual(new BatRunResult(1, string.Empty, $"{BatRunResult.ErrorPrefix}Could not replace '{directory.CacheFile}': it is not a cache that Snip wrote\n"), built);
        string outcome = $"could not remove the cache file {RustDebugText.Quote(directory.CacheFile)}: it is not a cache that Snip wrote";
        Assert.AreEqual(new BatRunResult(0, string.Format(null, Cleared, outcome), string.Empty), cleared);
        CollectionAssert.AreEqual(before, directory.Contents());
    }

    [TestMethod]
    public void BuildAndClear_DirectoryOfTheName_LeaveIt()
    {
        using AssetsDirectory directory = new();
        directory.Write("cache/snip-assets.bin/kept.txt", "x");
        string[] before = directory.Contents();

        Assert.AreEqual(1, directory.System.Run("cache", "--build").ExitCode);
        StringAssert.Contains(directory.System.Run("cache", "--clear").Output, "it is not a cache that Snip wrote");

        CollectionAssert.AreEqual(before, directory.Contents());
    }

    // A link is not followed out of the directory, even to a cache of Snip's, and is left itself.
    [TestMethod]
    public void BuildAndClear_LinkOfTheName_LeaveItAndWhatItPointsTo()
    {
        using AssetsDirectory directory = new();
        _ = directory.System.Run("cache", "--build", "--target", Path.Combine(directory.Root, "elsewhere"));
        string pointedTo = Path.Combine(directory.Root, "elsewhere", "snip-assets.bin");
        LinkedCache files = new(directory.System.UserFilesOnDisk!, Path.Combine("/k", "snip-assets.bin"), pointedTo);
        CustomAssetsFile link = new(files, "/k");

        Assert.AreEqual("it is not a cache that Snip wrote", link.FindReasonToKeep());
        Assert.IsTrue(link.IsPresent);
        Assert.IsTrue(File.Exists(pointedTo));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)] // Windows lets only an administrator or a developer make links.
    public void BuildAndClear_LinksOnDisk_AreLeft()
    {
        foreach (string target in new[] { "elsewhere/snip-assets.bin", "no/such/file" })
        {
            using AssetsDirectory directory = new();
            _ = directory.System.Run("cache", "--build", "--target", Path.Combine(directory.Root, "elsewhere"));
            _ = Directory.CreateDirectory(directory.Cache);
            _ = File.CreateSymbolicLink(directory.CacheFile, Path.Combine(directory.Root, target));

            Assert.AreEqual(1, directory.System.Run("cache", "--build").ExitCode);
            StringAssert.Contains(directory.System.Run("cache", "--clear").Output, "it is not a cache that Snip wrote");

            Assert.IsNotNull(new FileInfo(directory.CacheFile).LinkTarget);
            Assert.IsTrue(File.Exists(Path.Combine(directory.Root, "elsewhere", "snip-assets.bin")));
        }
    }

    [TestMethod]
    public void Clear_Cache_DeletesSnipsFileAlone()
    {
        using AssetsDirectory directory = new();
        directory.WriteSources();
        _ = directory.System.Run("cache", "--build");
        foreach (string name in new[] { "themes.bin", "syntaxes.bin", "metadata.yaml", "other.txt", "sub/snip-assets.bin" })
        {
            directory.Write("cache/" + name, "x");
        }

        string[] before = directory.Contents();

        BatRunResult result = directory.System.Run("cache", "--clear");

        Assert.AreEqual(new BatRunResult(0, string.Format(null, Cleared, "okay"), string.Empty), result);
        CollectionAssert.AreEqual(before.Where(entry => !entry.StartsWith("cache/snip-assets.bin", StringComparison.Ordinal)).ToArray(), directory.Contents());
    }

    [TestMethod]
    public void Clear_FileThatCannotBeRead_SaysWhyAndDeletesNothing()
    {
        BatTestSystem system = new();
        string cache = Path.Combine("/k", "snip-assets.bin");
        system.UserFiles.Files[cache] = [];
        FailingReads files = new(system.UserFiles);

        Assert.AreEqual("Permission denied (os error 13)", new CustomAssetsFile(files, "/k").FindReasonToKeep());
    }

    [TestMethod]
    [DataRow("--build")]
    [DataRow("--clear")]
    public void BuildAndClear_WhereSideEffectsAreRefused_ChangeNothing(string option)
    {
        using AssetsDirectory directory = new();
        directory.WriteSources();
        _ = directory.System.Run("cache", "--build");
        string[] before = directory.Contents();
        using SideEffectRefusalScope refusal = SideEffectGate.StartRefusing();

        _ = directory.System.Run("cache", option);

        CollectionAssert.AreEqual(before, directory.Contents());
        StringAssert.Contains(refusal.FirstRefusal, "writing the file '" + directory.CacheFile);
    }

    private static string ThemePath(string name) => Path.Combine("/s", "themes", name);

    private static void AddTheme(BatTestSystem system, string name, string text) => system.UserFiles.Files[ThemePath(name)] = Encoding.UTF8.GetBytes(text);

    private static IReadOnlyList<CustomAsset> BuiltThemes(BatTestSystem system) =>
        CustomAssetsFormat.Read(system.UserFiles.Files[Path.Combine("/t", "snip-assets.bin")])!.Themes;

    /// <summary>A disk whose files cannot be read.</summary>
    private sealed class FailingReads(IBatUserFiles files) : BatUserFilesWrapper(files)
    {
        public override BatFileContents ReadStart(string path, int most) => new(null, "Permission denied (os error 13)");
    }

    /// <summary>A disk where no file can be given another's name.</summary>
    private sealed class FailingMoves(IBatUserFiles files) : BatUserFilesWrapper(files)
    {
        public override string? MoveOver(string path, string replaced) => "Permission denied (os error 13)";
    }

    /// <summary>A disk with one link.</summary>
    private sealed class LinkedCache(IBatUserFiles files, string link, string target) : BatUserFilesWrapper(files)
    {
        public override bool IsLink(string path) => path == link;

        public override bool Exists(string path) => base.Exists(path == link ? target : path);
    }
}
