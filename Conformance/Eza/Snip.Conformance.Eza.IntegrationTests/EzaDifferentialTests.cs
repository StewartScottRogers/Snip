using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Eza;

/// <summary>
/// Runs <c>snip list</c> and the pinned eza 0.23.5 on the same fixture, one test per row of the Measurements and
/// Exit codes tables in Documentation/Product/Upstreams/Eza.md, and compares exit code, standard output and standard
/// error byte for byte. The texts that are Snip's own (ADR-0275) are left out of the comparison: the help text but for the
/// options it lists, the first line of the version, the messages for what eza refuses in words of its own and the line
/// <c>--code</c> prints when it counts nothing.
/// </summary>
/// <remarks>
/// The harness always redirects standard input, and eza then reads file names from it, so every case names its
/// paths. Every entry of the fixture carries <see cref="FixtureTreeBuilder.DefaultTimestamp" />, and both programs run
/// in the same time zone, so the long view's dates agree. Both programs get eza's environment variables removed, so
/// the developer's own settings never reach either. eza publishes no macOS binary, so there every case ends
/// Inconclusive. Measured on Windows x64 and on Linux x86_64 (the musl release under WSL); a case whose answer
/// differs by platform is pinned per platform. The created-time cases compare with the glibc build on Linux x86_64,
/// since the musl build shows no time a file was made (ADR-0572).
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class EzaDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    // The tree Eza.md was measured on.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("a.txt", "hello\n")
        .AddFileOfSize("big.bin", 2000)
        .AddFile(".hidden", string.Empty)
        .AddFile("src/main.rs", string.Empty)
        .AddFile("src/sub/lib.rs", string.Empty);

    // Lines of code in several languages, in a repository whose ignore files eza's two builds read differently.
    private static readonly FixtureTreeBuilder SourceTree = new FixtureTreeBuilder()
        .AddFile(".git/HEAD", "ref: refs/heads/main\n")
        .AddDirectory(".git/objects")
        .AddDirectory(".git/refs")
        .AddFile(".gitignore", "*.lua\n/build\nsrc/gen.go\n")
        .AddFile("a.txt", "hello\n")
        .AddFile("build/out.js", "x\n/*\n\n*/ y\n")
        .AddFile("src/.gitignore", "skip.c\n")
        .AddFile("src/a.py", "# c\nimport os\n\"\"\"\ndoc\n\"\"\"\n\nx=1\n")
        .AddFile("src/gen.go", string.Concat(Enumerable.Repeat("x\n", 1234)))
        .AddFile("src/latin1.c", [0x61, 0x0A, 0xE9, 0x0A])
        .AddFile("src/main.rs", "// c\nfn main() {\n\n  let a = \"//x\"; // t\n  /* b\n\n  */\n}\n")
        .AddFile("src/skip.c", "x\n")
        .AddFile("src/x.lua", "x\n");

    // A repository that is also its user's home directory, so that git's configuration can be named without a full path.
    private static readonly FixtureTreeBuilder UserConfigurationTree = new FixtureTreeBuilder()
        .AddFile(".git/HEAD", "ref: refs/heads/main\n")
        .AddDirectory(".git/objects")
        .AddDirectory(".git/refs")
        .AddFile(".gitconfig", "[core]\n\texcludesFile = \"user ignore\" # the user's\n")
        .AddFile("user ignore", "*.rs\n")
        .AddFile("a.rs", "fn main() {}\n")
        .AddFile("b.py", "x = 1\n");

    // As above, but the excludes file is named by a file that an include section of the user's or the repository's configuration
    // names. The patterns are relative, so that the tree may stand anywhere.
    private static FixtureTreeBuilder IncludingConfigurationTree(string section, bool inRepository) => new FixtureTreeBuilder()
        .AddFile(".git/HEAD", "ref: refs/heads/main\n")
        .AddDirectory(".git/objects")
        .AddDirectory(".git/refs")
        .AddFile(inRepository ? ".git/config" : ".gitconfig", $"[{section}]\n\tpath = {(inRepository ? "../work" : "work")}\n")
        .AddFile("work", "[core]\n\texcludesFile = \"user ignore\"\n")
        .AddFile("user ignore", "*.rs\n")
        .AddFile("a.rs", "fn main() {}\n")
        .AddFile("b.py", "x = 1\n");

    // Added to the tree as a symbolic link each: to a file in a directory, a directory, nothing, and a loop.
    private static readonly (string Path, string Target)[] SymbolicLinks =
        [("links/file", "../src/main.rs"), ("links/directory", "../src/"), ("links/broken", "no/such file"), ("links/loop", "loop")];

    private const string NixHash = "3n4gpgvpwz0h7wcj8m2k5s1b9d6f0a4q";

    private static readonly FixtureTreeBuilder NixTree = new FixtureTreeBuilder()
        .AddFile($"store/{NixHash}-hello world/bin/{NixHash}-hello", string.Empty)
        .AddFile($"store/{NixHash}.drv", string.Empty);

    // Entries of a few sizes and one time, made in an order that is not their names', and an empty directory.
    private static readonly FixtureTreeBuilder TiedTree = Enumerable.Range(0, 60).Select(number => number * 7 % 60).Aggregate(
        new FixtureTreeBuilder().AddDirectory("empty"),
        (tree, number) => tree
            .AddFile($"{(number % 9 == 0 ? "." : "N")}{number}", new string('x', number % 3))
            .AddFile($"d{number % 6}/f{number}", "x"));

    // Every variable Eza.md lists, and its EXA_ fallback, removed.
    private static readonly string[] EzaVariables =
    [
        "COLUMNS", "NO_COLOR", "LS_COLORS", "EZA_COLORS", "EXA_COLORS", "EZA_STRICT", "EXA_STRICT", "EZA_GRID_ROWS",
        "EXA_GRID_ROWS", "EZA_ICON_SPACING", "EXA_ICON_SPACING", "EZA_OVERRIDE_GIT", "EXA_OVERRIDE_GIT", "EZA_MIN_LUMINANCE",
        "EZA_ICONS_AUTO", "EZA_STDIN_SEPARATOR", "EZA_CONFIG_DIR",
    ];

    // The eza that asks Linux for the time a file was made. The pinned x86_64 release is built with musl and shows -, so
    // there it is the same release's glibc build, named by SNIP_UPSTREAM_EZA_GNU; elsewhere the pinned one (ADR-0572).
    private static readonly string BirthTimeReadingEza =
        OperatingSystem.IsLinux() && RuntimeInformation.OSArchitecture == Architecture.X64 ? "eza_gnu" : "eza";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-1", ".")]
    [DataRow(".")]
    public async Task Listing_PrintsOneNamePerLineToAPipe_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(arguments);

    [TestMethod]
    [DataRow("-1a", ".")]
    [DataRow("-1A", ".")]
    [DataRow("-1aa", ".")]
    public async Task All_AddsHiddenEntries_MatchesEza(params string[] arguments) => await AssertMatchesEzaAsync(arguments);

    [TestMethod]
    [DataRow("-1", "--sort=size", ".")]
    [DataRow("-1", "-r", ".")]
    [DataRow("-1", "-s", "ext", ".")]
    [DataRow("-1", "--group-directories-first", ".")]
    public async Task Sorting_OrdersTheEntries_MatchesEza(params string[] arguments) => await AssertMatchesEzaAsync(arguments);

    // Both programs list one tree: two fresh copies need not get inodes in the same order.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("-1", "-s", "inode", ".")]
    [DataRow("-1", "-r", "--sort=inode", ".")]
    [DataRow("-T", "-a", "-s", "inode", ".")]
    public async Task SortByInodeOnUnix_OrdersTheEntries_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(new EzaRun { SharesOneTree = true }, arguments);

    // Both programs list one tree: the order is the directory's own, and two fresh copies need not have the same.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("-1", ".")]
    [DataRow("-1", "-r", ".")]
    [DataRow("-1", "--group-directories-first", ".")]
    [DataRow("-1", "--group-directories-last", ".")]
    [DataRow("-1", "-a", ".")]
    [DataRow("-T", ".")]
    [DataRow("-T", "-a", "-r", ".")]
    [DataRow("-1", "-R", ".")]
    [DataRow("-1", "-R", "-r", "--group-directories-first", ".")]
    [DataRow("-l", ".")]
    [DataRow("-l", "-T", "-a", ".")]
    [DataRow("-1", "empty")]
    public async Task EntriesThatSortAlikeOnUnix_KeepTheDirectorysOrder_MatchesEza(params string[] arguments)
    {
        foreach (string field in new[] { "none", "size", "date", "age" })
        {
            await AssertMatchesEzaAsync(new EzaRun { Tree = TiedTree, SharesOneTree = true, Links = [("Zlink", "d1"), ("Alink", "N1")] }, ["-s", field, .. arguments]);
        }
    }

    // Both programs list one tree: a birth time cannot be set, so two copies never share one.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("-l", "-U", "--time-style=+%Y-%m-%d %H:%M:%S.%6f %z", ".")]
    [DataRow("-l", "-U", "-m", "-X", "--time-style=+%Y-%m-%d %H:%M:%S.%6f", "links")]
    [DataRow("-l", "--time=created", "--sort=created", "-r", "--time-style=+%s.%6f", ".", "links")]
    public async Task CreatedTimeOnUnix_IsTheBirthTime_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(new EzaRun { Upstream = BirthTimeReadingEza, SharesOneTree = true, Links = SymbolicLinks }, arguments);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task SortByInodeOnWindows_IsRefusedWithExitTwo_MatchesEza() => await AssertMatchesEzaAsync("-1", "-s", "inode", ".");

    // eza's man page lists these spellings beside the color ones; the binary decides what it takes.
    [TestMethod]
    [DataRow("-1", "--colour-scale", ".")]
    [DataRow("-1", "--colour-scale=size", ".")]
    [DataRow("-1", "--colour-scale-mode=fixed", ".")]
    public async Task ColourScaleSpellings_AreAnsweredAsTheBinaryAnswers_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(arguments);

    [TestMethod]
    [DataRow("-1D", ".")]
    [DataRow("-1f", ".")]
    [DataRow("-1", "-I", "*.txt|*.bin", ".")]
    [DataRow("-1", "-d", "src")]
    public async Task Filtering_KeepsTheEntriesAsked_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(arguments);

    [TestMethod]
    [DataRow("-w", "20", ".")]
    [DataRow("-x", "-w", "20", ".")]
    [DataRow("-G", ".")]
    [DataRow("-G", "-R", ".")]
    [DataRow("-G", "-w", "0", ".")]
    [DataRow("-w", "0", ".")]
    public async Task Grid_FillsTheWidth_MatchesEza(params string[] arguments) => await AssertMatchesEzaAsync(arguments);

    [TestMethod]
    [DataRow("-T", ".")]
    [DataRow("-T", "-L", "1", ".")]
    [DataRow("-1R", ".")]
    [DataRow("-1R", "-f", ".")]
    [DataRow("-1R", "-f", "-D", "-L", "2", ".")]
    [DataRow("-1", "-f", "--no-symlinks", ".")]
    [DataRow("-1", "-f", "-aa", ".")]
    [DataRow("-T", "-f", "src", "a.txt")]
    [DataRow("-T", "-I", "src", "src", "a.txt")]
    [DataRow("-l", "-G", "-T", "--no-time", "-w", "200", "src", "a.txt")]
    [DataRow("-l", "-G", "-T", "--no-time", "src")]
    public async Task TreeAndRecurse_DescendIntoDirectories_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(arguments);

    // The argument's own path components use up levels of -R, and none of -T.
    [TestMethod]
    [DataRow("-1R", "-L", "1", ".")]
    [DataRow("-1R", "-L", "2", ".")]
    [DataRow("-1R", "-L", "3", ".")]
    [DataRow("-1R", "-L", "2", "src")]
    [DataRow("-1R", "-L", "3", "./src/.")]
    [DataRow("-1R", "-L", "4", "src/../src")]
    [DataRow("-1R", "-L", "5", "src/../src")]
    [DataRow("-1R", "-L", "3", "src", ".", "src/..")]
    [DataRow("-T", "-L", "1", "src/../src")]
    [DataRow("-T", "-R", "-L", "2", "src/../src")]
    public async Task Level_CountsTheArgumentsComponentsForRecurseOnly_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(arguments);

    [TestMethod]
    public async Task SeveralFiles_ListsFilesThenEachDirectoryUnderAHeading_MatchesEza() =>
        await AssertMatchesEzaAsync("-1", "a.txt", "src");

    [TestMethod]
    [DataRow("-lhB", "--time-style=long-iso", "a.txt")]
    [DataRow("-l", "--no-time", "--no-permissions", "a.txt", "big.bin")]
    [DataRow("-lb", "big.bin")]
    [DataRow("-l", "-O", "a.txt")]
    [DataRow("-l", "--no-time", "a.txt")]
    [DataRow("-l", "--time-style=iso", "a.txt")]
    [DataRow("-l", "--time-style=full-iso", "a.txt")]
    [DataRow("-l", "--time-style=+%Y", "a.txt")]
    public async Task LongView_PrintsTheColumnsAsked_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(arguments);

    // Eza.md's row is -lgHi; on Windows those columns are empty.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task LongViewGroupLinksInode_LeavesTheColumnsOutOnWindows_MatchesEza() =>
        await AssertMatchesEzaAsync("-lgHi", "src");

    // On Unix -i prints the inode, which differs between the two fresh copies of the fixture each program runs in,
    // so the Unix case leaves -i out.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task LongViewGroupLinks_PrintsTheUnixColumns_MatchesEza() => await AssertMatchesEzaAsync("-lgH", "src");

    [TestMethod]
    [DataRow("-1", "--color=always", "a.txt", "src")]
    [DataRow("-1", "--icons=always", "a.txt")]
    [DataRow("-T", "--icons=always", "--color=always", "src")]
    [DataRow("-1", "-d", "--icons=always", "--color=always", "src/main.rs", "src/sub")]
    [DataRow("-1", "-d", "--icons=always", "--color=always", "--hyperlink=always", "src/sub")]
    [DataRow("-l", "--no-time", "-g", "--color=always", "src")]
    public async Task ColourAndIcons_PaintTheNames_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(arguments);

    [TestMethod]
    [DataRow("1", "-lG", "--no-time", "-w", "200", "src")]
    [DataRow("2", "-lG", "--no-time", "-w", "200", "src")]
    [DataRow("9", "-lG", "--no-time", "--mounts", "-w", "200", "src")]
    [DataRow("x", "-l", "--no-time", "src")]
    public async Task GridRows_PrintsAShorterGridAsTheTable_MatchesEza(string rows, params string[] arguments) =>
        await AssertMatchesEzaAsync(new EzaRun { Environment = { ["EZA_GRID_ROWS"] = rows } }, arguments);

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("-1", "--color=always", "links")]
    [DataRow("-l", "--no-time", "--color=always", "--classify=always", "links")]
    [DataRow("-T", "--icons=always", "--color=always", "links")]
    [DataRow("-w", "80", "--color=always", "--classify=always", "links")]
    [DataRow("-lG", "-w", "200", "--no-time", "--color=always", "links")]
    [DataRow("-1", "--color=always", "--hyperlink=always", "links")]
    [DataRow("-1", "--absolute=follow", "links")]
    [DataRow("-1", "-X", "--color=always", "links")]
    [DataRow("-1R", "-f", ".")]
    [DataRow("-1R", "-f", "--no-symlinks", ".")]
    [DataRow("-1R", "-f", "--follow-symlinks", "-L", "3", ".")]
    [DataRow("-1", "-f", "--no-symlinks", "links")]
    [DataRow("-1", "-f", "--show-symlinks", "links")]
    [DataRow("-1", "-D", "--show-symlinks", "--no-symlinks", "links")]
    [DataRow("-1", "--show-symlinks", "--no-symlinks", "links")]
    public async Task LinksOnUnix_ShowTheirTargets_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(new EzaRun { SharesOneTree = true, Links = SymbolicLinks }, arguments);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("-l", "--no-time", ".")]
    [DataRow("-1", "-F", "--color=always", ".")]
    [DataRow("-T", "-l", ".")]
    [DataRow("-l", "-X", ".")]
    [DataRow("-1", "--group-directories-first", ".")]
    [DataRow("-1", "gone junction")]
    [DataRow("-l", "gone junction")]
    [DataRow("-1", "whole")]
    [DataRow("-l", "-d", "whole")]
    public async Task JunctionsOnWindows_ShowSizeAndTarget_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(
            new EzaRun { SharesOneTree = true, Junctions = [("whole", "src"), ("gone junction", "gone"), ("gone deep", @"no such\directory"), ("chain", "whole")] },
            arguments);

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("-1", "links/directory")]
    [DataRow("-R", "links/up")]
    [DataRow("-1", "links/again")]
    [DataRow("-1", "links/loop")]
    [DataRow("-T", "--follow-symlinks", "-L", "3", "links")]
    public async Task AbsoluteFollowBelowALink_PrintsTheRealPaths_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(new EzaRun { SharesOneTree = true, Links = [.. SymbolicLinks, ("links/again", "directory"), ("links/up", "..")] }, ["--absolute=follow", .. arguments]);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("-d", @"\")]
    [DataRow("-d", "/.")]
    [DataRow("-d", "$DRIVE")]
    [DataRow("-d", @"$DRIVE\")]
    [DataRow("-d", @"$DRIVE\Windows")]
    [DataRow("-d", "$DRIVE/Windows", @"$DRIVE\")]
    public async Task ADriveOnWindows_IsPrintedAsItsRoot_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync([.. arguments.Select(argument => argument.Replace("$DRIVE", System.Environment.GetEnvironmentVariable("SystemDrive"), StringComparison.Ordinal))]);

    [TestMethod]
    [DataRow("-l", "--no-time", "--total-size", ".")]
    [DataRow("-l", "--no-time", "--total-size", "-T", "src")]
    [DataRow("-1", "--total-size", "--sort=size", "-a", ".")]
    [DataRow("-l", "--no-time", "--mounts", ".")]
    [DataRow("-T", "--mounts", "--extended", ".")]
    [DataRow("-l", "--no-time", "--extended", ".")]
    [DataRow("-l", "--no-time", "--dereference", ".")]
    [DataRow("-l", "-g", "--no-time", "--smart-group", ".")]
    public async Task DetailOptions_ShowWhatEachAdds_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(arguments);

    [TestMethod]
    [DataRow("-1", "--short-nix", "store")]
    [DataRow("-T", "--short-nix", "--color=always", "store")]
    [DataRow("-1", "--short-nix", "--color=always", $"store/{NixHash}-hello world/bin/{NixHash}-hello")]
    [DataRow("-1", "-R", "--short-nix", "store")]
    public async Task ShortNix_AbbreviatesStoreHashes_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(new EzaRun { Tree = NixTree }, arguments);

    [TestMethod]
    [DataRow("--code", ".")]
    [DataRow("--code=lines", "--color=always", ".")]
    [DataRow("--code=percent", "src", "nosuch")]
    [DataRow("-l", "--no-time", "-h", "--loc", ".")]
    [DataRow("-l", "--no-time", "--loc=lines", "--color=always", "src")]
    [DataRow("-l", "--no-time", "--loc=percent", "-T", ".")]
    [DataRow("-l", "--no-time", "--loc", "-R", ".")]
    [DataRow("-l", "--no-time", "--loc", "-S", "src/main.rs", "src/a.py")]
    public async Task Code_CountsLinesByLanguage_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(new EzaRun { Tree = SourceTree }, arguments);

    // SourceTree is a repository with no commit, so its files are untracked or ignored.
    [TestMethod]
    [DataRow("-1", "--git-ignore", "-a", ".")]
    [DataRow("-T", "--git-ignore", ".")]
    [DataRow("-l", "--no-time", "--git", "-h", "-a", ".")]
    [DataRow("-l", "--no-time", "--git", "--color=always", "-T", ".")]
    [DataRow("-l", "--no-time", "--git", "-R", "src", "a.txt")]
    [DataRow("-l", "--no-time", "--git", "--no-git", ".")]
    [DataRow("-l", "--no-time", "--git-repos", "--color=always", "-d", ".", "src")]
    [DataRow("-l", "--no-time", "--git-repos", "src")]
    [DataRow("-l", "--no-time", "--git-repos-no-status", "-T", "-h", ".")]
    public async Task Git_ShowsStatusAndRepositories_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(new EzaRun { Tree = SourceTree }, arguments);

    [TestMethod]
    [DataRow("HOME", ".", "-1", "--git-ignore", ".")]
    [DataRow("HOME", ".", "-l", "--no-time", "--git", ".")]
    [DataRow("HOME", ".", "--code", ".")]
    [DataRow("GIT_CONFIG_GLOBAL", ".gitconfig", "-1", "--git-ignore", ".")]
    [DataRow("GIT_CONFIG_GLOBAL", ".gitconfig", "-l", "--no-time", "--git", ".")]
    [DataRow("GIT_CONFIG_GLOBAL", ".gitconfig", "--code", ".")]
    public async Task Git_UserConfigurationThatAVariableNames_MatchesEza(string variable, string value, params string[] arguments) =>
        await AssertMatchesEzaAsync(new EzaRun { Tree = UserConfigurationTree, Environment = { [variable] = value } }, arguments);

    [TestMethod]
    [DataRow("include", false)]
    [DataRow("include \"x\"", false)]
    [DataRow("includeIf \"gitdir:.git\"", false)]
    [DataRow("includeIf \"gitdir:.GIT\"", false)]
    [DataRow("includeIf \"gitdir/i:.GIT\"", false)]
    [DataRow("includeIf \"gitdir/i:.GIT\"", true)]
    [DataRow("includeIf \"onbranch:main\"", false)]
    [DataRow("includeIf \"onbranch:other\"", false)]
    [DataRow("includeIf \"nonsense:main\"", false)]
    public async Task Git_ExcludesFileNamedByAnIncludedFile_MatchesEza(string section, bool inRepository)
    {
        FixtureTreeBuilder tree = IncludingConfigurationTree(section, inRepository);
        foreach (string[] arguments in new string[][] { ["-l", "--no-time", "--git", "."], ["-1", "--git-ignore", "."], ["--code", "."] })
        {
            await AssertMatchesEzaAsync(new EzaRun { Tree = tree, Environment = { ["HOME"] = "." } }, arguments);
        }
    }

    [TestMethod]
    public async Task OverrideGit_RemovesTheColumns_MatchesEza() =>
        await AssertMatchesEzaAsync(new EzaRun { Tree = SourceTree, Environment = { ["EZA_OVERRIDE_GIT"] = "" } }, "-l", "--no-time", "--git", ".");

    [TestMethod]
    [DataRow("--help")]
    [DataRow("-?")]
    public async Task Help_ListsTheOptionsEzaLists(string option)
    {
        DifferentialOutcome outcome = await RunBothAsync(new EzaRun(), option);

        AssertSameExitCodeAndStandardError(outcome);
        string[] listedByEza = ListedOptions(outcome.Upstream);
        Assert.IsNotEmpty(listedByEza);
        CollectionAssert.AreEquivalent(listedByEza, ListedOptions(outcome.Snip));
    }

    [TestMethod]
    [DataRow("--version")]
    [DataRow("-v")]
    public async Task Version_PrintsEzasTextAfterTheFirstLine(string option)
    {
        DifferentialOutcome outcome = await RunBothAsync(new EzaRun(), option);

        AssertSameExitCodeAndStandardError(outcome);
        Assert.AreEqual(AfterFirstLine(outcome.Upstream), AfterFirstLine(outcome.Snip));
    }

    [TestMethod]
    [DataRow("--bogus")]
    [DataRow("--color=bogus", ".")]
    [DataRow("--time=bogus", "-l", ".")]
    [DataRow("--absolute=bogus", ".")]
    [DataRow("-1F", ".")]
    [DataRow("-L", "x", "-T", ".")]
    [DataRow("-w", "x", ".")]
    [DataRow("-L")]
    public async Task ParserError_IsReportedWithExitTwo_MatchesEza(params string[] arguments) =>
        await AssertMatchesEzaAsync(arguments);

    // On Linux eza lists inode among the fields, on Windows it does not.
    [TestMethod]
    public async Task InvalidSortField_ListsTheFieldsWithExitTwo_MatchesEza() => await AssertMatchesEzaAsync("--sort=bogus", ".");

    [TestMethod]
    public async Task MissingFile_IsReportedAndTheRestListedWithExitTwo_MatchesEza() =>
        await AssertMatchesEzaAsync("-1", "nosuch", "a.txt");

    // What eza refuses with a sentence of its own, snip refuses with one of Snip's (ADR-0275).
    [TestMethod]
    [DataRow("EZA_STRICT", "1", "-1", "-l", "a.txt")]
    [DataRow("EZA_STRICT", "1", "-1", "-s", "name", "-s", "size", "a.txt")]
    [DataRow("EZA_STRICT", "1", "-l", "-x", "a.txt")]
    [DataRow("EZA_STRICT", "1", "-l", "-L", "1", "a.txt")]
    [DataRow("EZA_STRICT", "1", "-lT", "-aa", ".")]
    [DataRow("EZA_STRICT", null, "-T", "-aa", ".")]
    [DataRow("EZA_GRID_ROWS", "x", "-lG", "src")]
    [DataRow("EXA_GRID_ROWS", "", "-lG", "src")]
    [DataRow("COLUMNS", "abc", "-1", "src")]
    [DataRow("EZA_ICON_SPACING", "x", "-1", "--icons=always", "src")]
    [DataRow("EXA_ICON_SPACING", "-1", "-1", "--icons=always", "src")]
    public async Task RefusalInSnipsOwnWords_HasEzasExitCodeAndStream(string variable, string? value, params string[] arguments)
    {
        DifferentialOutcome outcome = await RunBothAsync(new EzaRun { Environment = { [variable] = value } }, arguments);

        Assert.AreEqual(3, outcome.Upstream.ExitCode);
        Assert.AreEqual(3, outcome.Snip.ExitCode);
        Assert.IsTrue(outcome.Upstream.StandardOutput.IsEmpty && outcome.Snip.StandardOutput.IsEmpty);
        Assert.IsFalse(outcome.Upstream.StandardError.IsEmpty || outcome.Snip.StandardError.IsEmpty);
    }

    // The advice below the possible values is Snip's own (ADR-0275); clap's lines above it are the same.
    [TestMethod]
    [DataRow("--time-style=bogus")]
    [DataRow("--time-style=+")]
    public async Task InvalidTimeStyle_HasEzasExitCodeAndClapsLines(string option)
    {
        DifferentialOutcome outcome = await RunBothAsync(new EzaRun(), option, "-l", ".");

        Assert.AreEqual(2, outcome.Upstream.ExitCode);
        Assert.AreEqual(2, outcome.Snip.ExitCode);
        Assert.IsTrue(outcome.Upstream.StandardOutput.IsEmpty && outcome.Snip.StandardOutput.IsEmpty);
        CollectionAssert.AreEqual(FirstTwoErrorLines(outcome.Upstream), FirstTwoErrorLines(outcome.Snip));
    }

    // The one line --code prints when it counts nothing is Snip's own (ADR-0275).
    [TestMethod]
    public async Task CodeWithNothingToCount_HasEzasExitCodeAndStream()
    {
        DifferentialOutcome outcome = await RunBothAsync(new EzaRun { Tree = SourceTree }, "--code", "a.txt");

        Assert.AreEqual(0, outcome.Upstream.ExitCode);
        Assert.AreEqual(0, outcome.Snip.ExitCode);
        Assert.IsTrue(outcome.Upstream.StandardError.IsEmpty && outcome.Snip.StandardError.IsEmpty);
        Assert.IsFalse(outcome.Upstream.StandardOutput.IsEmpty || outcome.Snip.StandardOutput.IsEmpty);
    }

    [TestMethod]
    public async Task EzaColors_PaintsByGlob_MatchesEza() =>
        await AssertMatchesEzaAsync(new EzaRun { Environment = { ["EZA_COLORS"] = "*.txt=31" } }, "-1", "--color=always", "a.txt");

    [TestMethod]
    public async Task Columns_NarrowsTheGrid_MatchesEza() =>
        await AssertMatchesEzaAsync(new EzaRun { Environment = { ["COLUMNS"] = "10" } }, ".");

    [TestMethod]
    public async Task NoColor_IsOverriddenByColorAlways_MatchesEza() =>
        await AssertMatchesEzaAsync(new EzaRun { Environment = { ["NO_COLOR"] = "1" } }, "--color=always", "-1", "src");

    [TestMethod]
    [DataRow("", "-1")]
    [DataRow("a.txt\nsrc\n", "-1")]
    [DataRow("a.txt\n", "--stdin", "-1")]
    public async Task StandardInput_NamesTheFilesToList_MatchesEza(string names, params string[] arguments) =>
        await AssertMatchesEzaAsync(new EzaRun { StandardInput = Encoding.UTF8.GetBytes(names) }, arguments);

    [TestMethod]
    [DataRow("a.txt\0src/main.rs\0")]
    [DataRow("\0\n")]
    [DataRow("a.txt\nno\0such\nsrc\0/sub\nsrc\n")]
    public async Task StandardInputWithNul_IsReportedAndTheRestListed_MatchesEza(string names)
    {
        foreach (string[] arguments in new string[][] { ["-1"], ["-1", "--stdin"], ["-l"], ["-R"], ["-T"], ["-l", "--git"], ["-l", "-@"], ["-l", "--total-size"], ["-a"], ["-d"] })
        {
            await AssertMatchesEzaAsync(new EzaRun { StandardInput = Encoding.UTF8.GetBytes(names) }, arguments);
        }
    }

    // The CR stays in the name: on Windows no file has it, and on Linux the message shows it.
    [TestMethod]
    [DataRow("a.txt\r\nbig.bin\r\n", "-1")]
    [DataRow("a.txt\r\nbig.bin\r\n", "-1", "--stdin")]
    [DataRow("src\r\na.txt\n", "-l")]
    [DataRow("\r\n", "-1")]
    public async Task StandardInputWithCrLf_KeepsTheCrInTheName_MatchesEza(string names, params string[] arguments) =>
        await AssertMatchesEzaAsync(new EzaRun { StandardInput = Encoding.UTF8.GetBytes(names) }, arguments);

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("   ")]
    [DataRow(":")]
    [DataRow("*?<>|")]
    [DataRow("a\"b")]
    [DataRow("nosuch/")]
    [DataRow("a.txt/")]
    [DataRow("nul")]
    [DataRow("CON")]
    [DataRow("src ")]
    [DataRow("src..")]
    [DataRow("...")]
    [DataRow(@"\\?\")]
    [DataRow(@"\\.\")]
    [DataRow(@"\\.\nul")]
    [DataRow(@"\\")]
    public async Task NameThatCannotBeRead_IsReported_MatchesEza(string name)
    {
        foreach (string[] options in new string[][] { ["-1"], ["-l"], ["-R"], ["-T"], ["-d"], ["-l", "--git"] })
        {
            await AssertMatchesEzaAsync([.. options, name, "a.txt"]);
        }
    }

    // Only on Windows: the pinned Linux eza is built with musl, whose text for "name too long" is not the system's own.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(300)]
    [DataRow(33000)]
    public async Task LongName_IsReported_MatchesEza(int length) =>
        await AssertMatchesEzaAsync(new EzaRun { StandardInput = Encoding.UTF8.GetBytes(new string('x', length) + "\na.txt\n") }, "-1");

    // eza crashes on such input, with an exit code of its platform; Snip says what is wrong (ADR-0388).
    [TestMethod]
    public async Task StandardInputThatIsNotUtf8_ListsNothingAsEzaDoes()
    {
        DifferentialOutcome outcome = await RunBothAsync(new EzaRun { StandardInput = [.. "a.txt\n"u8, 0xFF, 0x0A] }, "-1");

        Assert.AreEqual(0, outcome.Upstream.StandardOutput.Length);
        Assert.AreNotEqual(0, outcome.Upstream.ExitCode);
        Assert.AreEqual(0, outcome.Snip.StandardOutput.Length);
        Assert.AreEqual(2, outcome.Snip.ExitCode);
    }

    [TestMethod]
    public async Task StdinSeparator_SplitsTheNamesOnIt_MatchesEza() =>
        await AssertMatchesEzaAsync(
            new EzaRun { StandardInput = Encoding.UTF8.GetBytes("a.txt;big.bin"), Environment = { ["EZA_STDIN_SEPARATOR"] = ";" } },
            "-1");

    private Task AssertMatchesEzaAsync(params string[] arguments) => AssertMatchesEzaAsync(new EzaRun(), arguments);

    private async Task AssertMatchesEzaAsync(EzaRun run, params string[] arguments)
    {
        DifferentialOutcome outcome = await RunBothAsync(run, arguments);
        Assert.IsTrue(outcome.IsMatch, $"eza {string.Join(' ', arguments)}{System.Environment.NewLine}{outcome.DifferenceReport}");
    }

    private static void AssertSameExitCodeAndStandardError(DifferentialOutcome outcome)
    {
        Assert.AreEqual(outcome.Upstream.ExitCode, outcome.Snip.ExitCode);
        Assert.AreEqual(Encoding.UTF8.GetString(outcome.Upstream.StandardError.Span), Encoding.UTF8.GetString(outcome.Snip.StandardError.Span));
    }

    // The names alone, short and long, so that no sentence of either help text reaches a failure message.
    private static string[] ListedOptions(ProcessResult result) =>
        [.. Regex.Matches(Encoding.UTF8.GetString(result.StandardOutput.Span), "^ +((?:-\\S, )?--[a-z][a-z-]*)", RegexOptions.Multiline)
            .Select(match => match.Groups[1].Value)];

    private static string[] FirstTwoErrorLines(ProcessResult result) =>
        [.. Encoding.UTF8.GetString(result.StandardError.Span).Split('\n').Take(2)];

    private static string AfterFirstLine(ProcessResult result)
    {
        string text = Encoding.UTF8.GetString(result.StandardOutput.Span);
        return text[(text.IndexOf('\n', StringComparison.Ordinal) + 1)..];
    }

    private async Task<DifferentialOutcome> RunBothAsync(EzaRun run, params string[] arguments)
    {
        string? eza = UpstreamEnvironment.Find(run.Upstream, System.Environment.GetEnvironmentVariable);
        if (eza is null)
        {
            Assert.Inconclusive($"eza is not installed: set {UpstreamEnvironment.VariableName(run.Upstream)} with Set-DifferentialEnvironment.ps1 (eza publishes no macOS binary).");
        }

        Dictionary<string, string?> environment = EzaVariables.ToDictionary(name => name, string? (_) => null);
        foreach (KeyValuePair<string, string?> pair in run.Environment)
        {
            environment[pair.Key] = pair.Value;
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-eza-");
        try
        {
            DifferentialCase differentialCase = new(["list"], arguments) { StandardInput = run.StandardInput, Environment = environment };
            string fixtureRootPath = Path.Combine(temporary.FullName, "fixture");
            return run.SharesOneTree
                ? await RunBothOnOneTreeAsync(eza, differentialCase, run, fixtureRootPath)
                : await new DifferentialHarness(new ChildProcessRunner(), eza, SnipExecutablePath)
                    .RunAsync(differentialCase, run.Tree, fixtureRootPath, TestContext.CancellationToken);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private async Task<DifferentialOutcome> RunBothOnOneTreeAsync(string eza, DifferentialCase differentialCase, EzaRun run, string fixtureRootPath)
    {
        using FixtureTree tree = run.Tree.WriteTo(fixtureRootPath);
        foreach ((string path, string target) in run.Links)
        {
            string link = Path.Combine(tree.RootPath, path);
            Directory.CreateDirectory(Path.GetDirectoryName(link)!);
            File.CreateSymbolicLink(link, target);
        }

        foreach ((string path, string target) in run.Junctions)
        {
            await CreateJunctionAsync(Path.Combine(tree.RootPath, path), Path.Combine(tree.RootPath, target));
        }

        ProcessResult upstream = await RunAsync(eza, differentialCase.Arguments);
        ProcessResult snip = await RunAsync(SnipExecutablePath, [.. differentialCase.Subcommand, .. differentialCase.Arguments]);
        foreach ((string path, _) in run.Junctions)
        {
            // The link alone, before the tree is deleted: a recursive delete fails on a junction that leads nowhere.
            Directory.Delete(Path.Combine(tree.RootPath, path));
        }

        return new DifferentialOutcome(upstream, snip, ProcessResultComparer.DescribeDifferences(upstream, snip));

        Task<ProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments) =>
            new ChildProcessRunner().RunAsync(
                new ProcessCommand(executablePath, arguments, tree.RootPath)
                {
                    StandardInput = differentialCase.StandardInput,
                    Environment = differentialCase.Environment,
                },
                TestContext.CancellationToken);
    }

    private async Task CreateJunctionAsync(string path, string target)
    {
        ProcessResult made = await new ChildProcessRunner().RunAsync(
            new ProcessCommand("cmd.exe", ["/d", "/c", "mklink", "/J", path, target], Path.GetDirectoryName(path)!),
            TestContext.CancellationToken);
        Assert.AreEqual(0, made.ExitCode, Encoding.UTF8.GetString(made.StandardError.Span));
    }

    private sealed class EzaRun
    {
        // The upstream's variable to run, without SNIP_UPSTREAM_.
        public string Upstream { get; init; } = "eza";

        public byte[] StandardInput { get; init; } = [];

        public FixtureTreeBuilder Tree { get; init; } = Fixture;

        // Whether both programs run in the same tree on disk instead of a fresh copy each.
        public bool SharesOneTree { get; init; }

        // Symbolic links added to that one tree.
        public IReadOnlyList<(string Path, string Target)> Links { get; init; } = [];

        // Windows junctions added to that one tree, each to a path in it, which need not be there when the junction is listed.
        public IReadOnlyList<(string Path, string Target)> Junctions { get; init; } = [];

        public Dictionary<string, string?> Environment { get; } = [];
    }
}
