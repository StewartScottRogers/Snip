namespace Snip.Gdu.Options;

/// <summary>The two long values of gdu's log, measured from gdu 6.0.0.</summary>
[TestClass]
public sealed class GduLogTextTests
{
    private const string DefaultFlags =
        "{Style:{Footer:{TextColor:#000000 BackgroundColor:#2479D0 NumberColor:#FFFFFF} SelectedRow:{TextColor: BackgroundColor:} Marked:{TextColor: BackgroundColor:} "
        + "ResultRow:{NumberColor:#e67100 DirectoryColor:#3498db} Header:{TextColor:#000000 BackgroundColor:#2479D0 Hidden:false} "
        + "ProgressModal:{CurrentItemNameMaxLen:0 ShowDiskProgressBar:true} UseOldSizeBar:false ShowBarPercentage:false ShowItemCountBar:false} Sorting:{By: Order:} "
        + "CfgFile:c.yaml LogFile:/dev/null InputFile: OutputFile: OutputAttrs: IgnoreFromFile: IgnoreFromGitignore: IgnoreDirs:[/proc /dev /sys /run] "
        + "IgnoreDirPatterns:[] TypeFilter:[] ExcludeTypeFilter:[] MaxCores:0 Top:0 Depth:0 SequentialScanning:false ShowDisks:false ShowApparentSize:false "
        + "ShowRelativeSize:false ShowAnnexedSize:false ExclusiveSize:false ShowVersion:false SelfUpdate:false ShowItemCount:false ShowMTime:false NoColor:false "
        + "Mouse:false NonInteractive:false Interactive:false NoProgress:false NoUnicode:false NoCross:false NoHidden:false NoDelete:false NoViewFile:false "
        + "NoSpawnShell:false NoConfirmQuit:false FollowSymlinks:false Profiling:false ReadFromStorage:false DbPath: Summarize:false UseSIPrefix:false NoPrefix:false "
        + "ShowInKiB:false WriteConfig:false ReverseSort:false ChangeCwd:false DeleteInBackground:false DeleteInParallel:false TrashCommand: Shell: Since: Until: "
        + "MaxAge: MinAge: MinSize:0 ArchiveBrowsing:false CollapsePath:false ShowSymlinkTarget:false CtrlCQuits:false BrowseParentDirs:false Web:false "
        + "WebConfig:{Listen: OpenBrowser:true Browser:} Cleanup:{Exclude:[] Rules:[]}}";

    private const string DefaultSettings =
        "{Scan:{IgnoreDirs:[/proc /dev /sys /run] IgnoreDirPattern:<nil> IgnoreHidden:false IgnoreOtherFilesystems:false IncludeTypes:[] ExcludeTypes:[] TimeFilter:<nil> "
        + "TimeLocation:UTC MinSize:0 FollowSymlinks:false AnnexedSize:false ExclusiveSize:false ArchiveBrowsing:false} Display:{Colors:false Progress:false NoUnicode:false "
        + "ApparentSize:false RelativeSize:false SIPrefix:false NoPrefix:false FixedUnit: ItemCount:false MTime:false SymlinkTarget:false CollapsePath:false SortBy: SortOrder: "
        + "ReverseSort:false Top:0 Depth:0 Summarize:false} Delete:{Disabled:false InBackground:false InParallel:false TrashCommand:} TUI:{Style:{SelectedRowText: "
        + "SelectedRowBackground: MarkedText: MarkedBackground: FooterText:#000000 FooterBackground:#2479D0 FooterNumber:#FFFFFF HeaderText:#000000 HeaderBackground:#2479D0 "
        + "HeaderHidden:false ResultRowNumber:#e67100 ResultRowDirectory:#3498db CurrentItemNameMaxLen:0 ShowDiskProgressBar:true OldSizeBar:false ShowBarPercentage:false "
        + "ShowItemCountBar:false} Shell: NoViewFile:false NoSpawnShell:false NoConfirmQuit:false CtrlCQuits:false ChangeCwd:false BrowseParentDirs:false} "
        + "Export:{Attributes:map[]} Web:{Listen: OpenBrowser:true Browser: Cleanup:{Exclude:[] Rules:[]}}}";

    private static readonly GduRunFacts Listing = new(false, false, false, []);

    private static GduOptions Options(string configFile, params string[] arguments)
    {
        FakeConfigFileSystem files = new();
        files.Files["c.yaml"] = configFile;
        return GduCommandLine.Parse(["--config-file", "c.yaml", .. arguments], files).Options!;
    }

    [TestMethod]
    public void RuntimeFlags_Defaults_IsGosStruct()
    {
        Assert.AreEqual(DefaultFlags, GduLogText.RuntimeFlags(Options("")));
    }

    [TestMethod]
    public void Settings_Defaults_IsGosStruct()
    {
        Assert.AreEqual(DefaultSettings, GduLogText.Settings(Options(""), Listing));
    }

    [TestMethod]
    public void RuntimeFlagsAndSettings_CleanupRules_ShowEveryField()
    {
        GduOptions options = Options("cleanup:\n  exclude: [a, ~, \"b c\"]\n  rules: [~, {category: cache, dir: x*, markers: [p, q], hint: ~}]\nstyle: {marked: {text-color: red}, header: {hidden: true}}\n");

        string flags = GduLogText.RuntimeFlags(options);

        StringAssert.Contains(flags, "Cleanup:{Exclude:[a b c] Rules:[{Category:cache Confidence: Dir:x* File: Path: Under: Markers:[p q] Hint:}]}");
        StringAssert.Contains(flags, "Marked:{TextColor:red BackgroundColor:}");
        StringAssert.Contains(flags, "Header:{TextColor:#000000 BackgroundColor:#2479D0 Hidden:true}");
        StringAssert.Contains(
            GduLogText.Settings(options, Listing),
            "Cleanup:{Exclude:[a b c] Rules:[{Category:cache Confidence: Dir:x* File: Path: Under: Markers:[p q] Hint: safeWhenIgnored:false}]}");
    }

    [TestMethod]
    [DataRow("TimeFilter:(set) TimeLocation:Local", "--max-age", "7d")]
    [DataRow("FixedUnit:k", "-k")]
    [DataRow("OldSizeBar:true", "-u")]
    [DataRow("Export:{Attributes:map[asize:{} name:{}]}", "--output-attrs", "name, asize,name")]
    public void Settings_Option_ShowsWhatItComesTo(string expected, params string[] arguments)
    {
        StringAssert.Contains(GduLogText.Settings(Options("", arguments), Listing), expected);
    }

    [TestMethod]
    public void Settings_OldSizeBarInTheConfigFile_IsShown()
    {
        StringAssert.Contains(GduLogText.Settings(Options("style: {use-old-size-bar: true}\n"), Listing), "OldSizeBar:true");
    }

    [TestMethod]
    [DataRow(false, false, "", "Colors:false Progress:false")]
    [DataRow(false, true, "", "Colors:true Progress:true")]
    [DataRow(false, true, "-cp", "Colors:false Progress:false")]
    [DataRow(true, true, "", "Colors:true Progress:false")]
    [DataRow(true, false, "", "Colors:true Progress:false")]
    public void Settings_Terminal_DecidesColoursAndProgress(bool inTerminalUi, bool outputIsTerminal, string flags, string expected)
    {
        GduOptions options = flags.Length == 0 ? Options("") : Options("", flags);

        StringAssert.Contains(GduLogText.Settings(options, new GduRunFacts(inTerminalUi, outputIsTerminal, false, [])), expected);
    }

    // gdu prints the pattern's address in its memory.
    [TestMethod]
    public void Settings_PatternAndMountPoints_SaysThereIsAPatternAndListsTheMountPoints()
    {
        string settings = GduLogText.Settings(Options("", "-i", "/a"), new GduRunFacts(false, false, true, ["/m/n"]));

        StringAssert.Contains(settings, "IgnoreDirs:[/a /m/n] IgnoreDirPattern:(set) ");
    }

    [TestMethod]
    public void RuntimeFlagsAndSettings_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GduLogText.RuntimeFlags(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => GduLogText.Settings(null!, Listing));
        Assert.ThrowsExactly<ArgumentNullException>(() => GduLogText.Settings(new GduOptions(), null!));
    }
}
