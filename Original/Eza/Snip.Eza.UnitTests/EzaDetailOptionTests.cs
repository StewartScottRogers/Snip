using Snip.Eza.Metadata;
using Snip.Eza.Render.Names;
using Snip.Eza.Tree;

namespace Snip.Eza;

/// <summary>
/// Pins <c>--total-size</c>, <c>--mounts</c>, <c>--extended</c>, <c>--dereference</c>, <c>--smart-group</c> and
/// <c>--short-nix</c> to what eza 0.23.5 was measured to print on Linux and on Windows (ADR-0216). The fixture's
/// <see cref="EzaFixture.Windows"/> picks the platform's rules, so both are tested everywhere.
/// </summary>
[TestClass]
public sealed class EzaDetailOptionTests
{
    private const string Escape = "\u001b";
    private const string Hash = "3n4gpgvpwz0h7wcj8m2k5s1b9d6f0a4q";
    private const string Branch = Escape + "[1;90m";
    private const string Purple = Escape + "[0m" + Escape + "[35m";
    private static readonly string[] SizesOnly = ["-l", "-B", "--no-permissions", "--no-user", "--no-time"];
    private static readonly EntryMetadata LinuxLink = new(EntryKind.Symlink, 9) { UnixMode = (UnixFileMode)511, UserId = 0, UserName = "root", LinkCount = 1 };

    [TestMethod]
    public void Run_TotalSizeOffWindows_AddsUpEverythingBelowADirectory()
    {
        using EzaFixture fixture = new() { Windows = false };
        fixture.Metadata[fixture.PathOf("a.txt")] = new EntryMetadata(EntryKind.File, 6) { AllocatedBytes = 512 };
        fixture.Metadata[fixture.PathOf("src", "main.rs")] = new EntryMetadata(EntryKind.File, 30) { AllocatedBytes = 4096 };
        fixture.Metadata[fixture.PathOf("src", "sub", "lib.rs")] = new EntryMetadata(EntryKind.File, 4) { AllocatedBytes = 512 };

        (int exitCode, string output, _) = fixture.Run([.. SizesOnly, "-S", "--total-size", "-I", "main.rs|big.bin", fixture.Root]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(" 6   512 a.txt\n 0     0 empty\n34 4,608 src\n", output);
    }

    [TestMethod]
    public void Run_TotalSizeSortedBySize_SortsByTheTotals()
    {
        using EzaFixture fixture = new() { Windows = false };
        fixture.Metadata[fixture.PathOf("src", "main.rs")] = new EntryMetadata(EntryKind.File, 300);

        (_, string output, _) = fixture.Run("-1", "--total-size", "--sort=size", fixture.Root);

        Assert.AreEqual("empty\na.txt\nsrc\nbig.bin\n", output);
    }

    [TestMethod]
    public void Run_TotalSizeOverUnreadableEntries_CountsNothingForThem()
    {
        using EzaFixture fixture = new() { Windows = false };
        fixture.FailingReads[fixture.PathOf("big.bin")] = new UnauthorizedAccessException();

        (_, string output, _) = fixture.Run([.. SizesOnly, "-d", "--no-quotes", "--total-size", fixture.Root]);

        Assert.AreEqual($"6 {fixture.Root}\n", output);
    }

    [TestMethod]
    public void Run_TotalSizeOfADirectoryThatCannotBeListed_ShowsNone()
    {
        using EzaFixture fixture = new() { Windows = false };
        string gone = fixture.PathOf("src", "gone");
        fixture.Metadata[gone] = new EntryMetadata(EntryKind.Directory, 0);

        (_, string output, _) = fixture.Run([.. SizesOnly, "-d", "--no-quotes", "--total-size", gone]);

        Assert.AreEqual($"- {gone}\n", output);
    }

    [TestMethod]
    public void Run_TotalSizeOnWindows_ChangesNothing()
    {
        using EzaFixture fixture = new() { Windows = true };

        (_, string output, _) = fixture.Run([.. SizesOnly, "--total-size", fixture.Root]);

        Assert.AreEqual("    6 a.txt\n2,000 big.bin\n    - empty\n    - src\n", output);
    }

    [TestMethod]
    public void Run_DereferenceOffWindows_ShowsTheTargetsFacts()
    {
        using EzaFixture fixture = new() { Windows = false };
        string link = fixture.PathOf("src", "main.rs");
        fixture.Metadata[link] = LinuxLink;
        fixture.LinkTargets[link] = new EntryMetadata(EntryKind.File, 5000) { UnixMode = (UnixFileMode)420, UserId = 1000, UserName = "alice" };

        (_, string output, _) = fixture.Run("-l", "-X", "--no-time", "-I", "sub", fixture.PathOf("src"));
        (_, string own, _) = fixture.Run("-l", "--no-time", "-I", "sub", fixture.PathOf("src"));

        Assert.AreEqual("lrw-r--r-- 5.0k alice main.rs\n", output);
        Assert.AreEqual("lrwxrwxrwx - root main.rs\n", own);
    }

    [TestMethod]
    public void Run_DereferenceABrokenLink_ShowsDashesAndPaintsTheNameAsAnOrphan()
    {
        using EzaFixture fixture = new() { Windows = false };
        fixture.Metadata[fixture.PathOf("src", "main.rs")] = LinuxLink;

        (_, string output, _) = fixture.Run("-lo", "-X", "-I", "sub", fixture.PathOf("src"));
        (_, string painted, _) = fixture.Run("-1", "-X", "-I", "sub", "--color=always", "--hyperlink=always", fixture.PathOf("src"));

        Assert.AreEqual("---- ---------- - - - main.rs\n", output);
        string itself = Path.Join(RealPath(fixture.PathOf("src")), "main.rs");
        Assert.AreEqual($"{FileHyperlink.Open(itself)}{Escape}[31mmain.rs{Escape}[0m{FileHyperlink.Close}\n", painted);
    }

    [TestMethod]
    public void Run_DereferenceABrokenLinkOnWindows_KeepsItsOwnPath()
    {
        using EzaFixture fixture = new() { Windows = true };
        string link = fixture.PathOf("src", "main.rs");
        fixture.Metadata[link] = new EntryMetadata(EntryKind.Symlink, 0) { WindowsAttributes = FileAttributes.ReparsePoint };

        (_, string output, _) = fixture.Run("-1", "-X", "-I", "sub", "--no-quotes", "--absolute=follow", fixture.PathOf("src"));

        Assert.AreEqual($"\\\\?\\{Path.Join(RealPath(fixture.PathOf("src")), "main.rs")}\n", output);
    }

    [TestMethod]
    [DataRow(false, "- root :")]
    [DataRow(true, "- 0 :")]
    public void Run_SmartGroup_PrintsAColonForAGroupNamedAsTheUser(bool numeric, string expected)
    {
        using EzaFixture fixture = new() { Windows = false };
        fixture.Metadata[fixture.PathOf("src", "main.rs")] = LinuxLink with { GroupId = 0, GroupName = "root" };
        string[] options = ["-lg", "--no-permissions", "--no-time", "-I", "sub", "--smart-group", .. numeric ? ["-n"] : Array.Empty<string>()];

        (_, string output, _) = fixture.Run([.. options, fixture.PathOf("src")]);

        Assert.AreEqual(expected + " main.rs\n", output);
    }

    [TestMethod]
    public void Run_ShortNix_AbbreviatesTheHashInNamesAndParentsButNotHeadings()
    {
        using EzaFixture fixture = new();
        string directory = fixture.PathOf("empty", Hash + "-d ir");
        Directory.CreateDirectory(directory);
        string file = Path.Join(directory, Hash + "-x");
        File.WriteAllText(file, string.Empty);

        (_, string listed, _) = fixture.Run("-1", "--short-nix", fixture.PathOf("empty"));
        (_, string headed, _) = fixture.Run("-R1", "--short-nix", "--no-quotes", fixture.PathOf("empty"));
        (_, string argument, _) = fixture.Run("-1", "--short-nix", "--no-quotes", "r/" + Hash + "-e/");

        Assert.AreEqual("3n4gpgvp…'-d ir'\n", listed);
        Assert.AreEqual($"3n4gpgvp…-d ir\n\n{directory}:\n3n4gpgvp…-x\n", headed);
        Assert.AreEqual(string.Empty, argument);
    }

    [TestMethod]
    public void Run_ShortNixOfAFileArgument_AbbreviatesAHashInItsParentAfterASlash()
    {
        using EzaFixture fixture = new();
        string directory = fixture.PathOf(Hash + "-d");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Join(directory, "x"), string.Empty);
        string root = fixture.Root.Replace('\\', '/');

        (_, string output, _) = fixture.Run("-1", "--short-nix", "--no-quotes", $"{root}/{Hash}-d/x");

        Assert.AreEqual($"{root}/3n4gpgvp…-d", output[..^3]);
    }

    [TestMethod]
    public void Run_Mounts_PrintTheLastMountAfterTheNameInLongAndTreeViewsOnly()
    {
        using EzaFixture fixture = new();
        AddMounts(fixture);

        (_, string longView, _) = fixture.Run([.. SizesOnly, "-M", "-D", fixture.Root]);
        (_, string tree, _) = fixture.Run("-T", "-M", "-D", "--no-quotes", "-L", "1", fixture.Root);
        (_, string oneLine, _) = fixture.Run("-1", "-M", "-D", fixture.Root);
        (_, string gridDetails, _) = fixture.Run([.. SizesOnly, "-G", "-w", "80", "-M", "-D", fixture.Root]);
        (_, string without, _) = fixture.Run([.. SizesOnly, "-D", fixture.Root]);

        Assert.AreEqual("- empty [disk (ext4)]\n- src\n", longView);
        Assert.AreEqual($"{fixture.Root}\n├── empty [disk (ext4)]\n└── src\n", tree);
        Assert.AreEqual("empty\nsrc\n", oneLine);
        Assert.IsFalse(gridDetails.Contains("ext4", StringComparison.Ordinal));
        Assert.AreEqual("- empty\n- src\n", without);
    }

    [TestMethod]
    public void Run_DirectoryMountedOn_IsPaintedAsOneInEveryView()
    {
        using EzaFixture fixture = new();
        AddMounts(fixture);
        fixture.MountPoints.Add(new MountPoint(fixture.PathOf("a.txt"), "file", "ext4"));

        (_, string output, _) = fixture.Run("-1", "--color=always", "-I", "big.bin|src", fixture.Root);

        Assert.AreEqual($"a.txt\n{Escape}[1;4;34mempty{Escape}[0m\n", output);
    }

    [TestMethod]
    public void Run_MountsOfLinks_AreTheTargetsAndNoneForABrokenLink()
    {
        using EzaFixture fixture = new();
        AddMounts(fixture);
        string broken = fixture.PathOf("nosuch");
        fixture.Symlinks.Add(fixture.PathOf("empty"));
        fixture.LinkTargets[fixture.PathOf("empty")] = new EntryMetadata(EntryKind.Directory, 0);
        fixture.Metadata[broken] = new EntryMetadata(EntryKind.Symlink, 0);
        fixture.MountPoints.Add(new MountPoint(broken, "never", "ext4"));

        (_, string output, _) = fixture.Run([.. SizesOnly, "--no-filesize", "--no-quotes", "-d", "-M", fixture.PathOf("empty"), broken]);

        Assert.AreEqual($"{fixture.PathOf("empty")} [disk (ext4)]\n{broken}\n", output);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_LinksLeadingToEachOther_AreListedAsBroken()
    {
        using EzaFixture fixture = new();
        AddMounts(fixture);
        File.CreateSymbolicLink(fixture.PathOf("empty", "one"), "two");
        File.CreateSymbolicLink(fixture.PathOf("empty", "two"), "one");

        (int exitCode, string output, _) = fixture.Run("-lX", "--no-user", "--no-time", fixture.PathOf("empty"));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("---------- - one\n---------- - two\n", output);
    }

    [TestMethod]
    public void Run_MountsOfTheFileSystemRoot_FindItsMount()
    {
        using EzaFixture fixture = new();
        string root = Path.GetPathRoot(Path.GetTempPath())!;
        fixture.MountPoints.Add(new MountPoint(Path.TrimEndingDirectorySeparator(root), "disk", "ext4"));

        (_, string output, _) = fixture.Run([.. SizesOnly, "--no-quotes", "-d", "-M", root]);

        StringAssert.EndsWith(output, " [disk (ext4)]\n");
    }

    [TestMethod]
    public void Run_ExtendedLong_ListsEachAttributeBelowItsEntry()
    {
        using EzaFixture fixture = new() { Windows = false };
        AddAttributes(fixture, fixture.PathOf("src", "main.rs"));

        (_, string output, _) = fixture.Run([.. SizesOnly, "-@", fixture.PathOf("src")]);
        (_, string oneLine, _) = fixture.Run("-1", "-@", fixture.PathOf("src"));

        Assert.AreEqual("0 main.rs\n  ├── user.a: \"1\"\n  └── user.b: <empty>\n- sub\n", output);
        Assert.AreEqual("main.rs\nsub\n", oneLine);
    }

    [TestMethod]
    public void Run_ExtendedTree_DrawsAttributesBeforeTheEntriesBelow()
    {
        using EzaFixture fixture = new() { Windows = false };
        AddAttributes(fixture, fixture.PathOf("src"), fixture.PathOf("src", "main.rs"), fixture.PathOf("src", "sub"));

        (_, string output, _) = fixture.Run("-T", "-@", "-L", "1", "--no-quotes", fixture.PathOf("src"));

        Assert.AreEqual(
            fixture.PathOf("src") + "\n"
            + "├── user.a: \"1\"\n├── user.b: <empty>\n"
            + "├── main.rs\n│   ├── user.a: \"1\"\n│   └── user.b: <empty>\n"
            + "└── sub\n    ├── user.a: \"1\"\n    └── user.b: <empty>\n",
            output);
    }

    [TestMethod]
    public void Run_ExtendedColoured_PaintsTheBranchAndTheAttribute()
    {
        using EzaFixture fixture = new() { Windows = false };
        fixture.Environment["EZA_COLORS"] = "xa=35";
        AddAttributes(fixture, fixture.PathOf("src", "main.rs"));

        (_, string output, _) = fixture.Run([.. SizesOnly, "--no-filesize", "-f", "-@", "--color=always", fixture.PathOf("src")]);

        StringAssert.EndsWith(output, $"\n{Branch}├── {Purple}user.a: \"1\"{Escape}[0m\n{Branch}└── {Purple}user.b: <empty>{Escape}[0m\n");
    }

    [TestMethod]
    public void Run_LongWithoutExtended_MarksTheEntryThatHasAttributes()
    {
        using EzaFixture fixture = new() { Windows = false };
        string path = fixture.PathOf("src", "main.rs");
        fixture.Metadata[path] = new EntryMetadata(EntryKind.File, 1) { UnixMode = (UnixFileMode)420 };
        AddAttributes(fixture, path);

        (_, string output, _) = fixture.Run("-lf", "--no-time", "--no-user", fixture.PathOf("src"));

        Assert.AreEqual(".rw-r--r--@ 1 main.rs\n", output);
    }

    private static void AddMounts(EzaFixture fixture)
    {
        // The temporary directory may itself be reached through a link, as macOS's is.
        fixture.MountPoints.Add(new MountPoint(RealPath(fixture.PathOf("empty")), "covered", "tmpfs"));
        fixture.MountPoints.Add(new MountPoint(RealPath(fixture.PathOf("empty")), "disk", "ext4"));
    }

    private static string RealPath(string path) => new FileSystemDirectorySource((path, _) => new EntryMetadata(EntryKind.File, 0)).IdentityOf(path);

    private static void AddAttributes(EzaFixture fixture, params string[] paths)
    {
        foreach (string path in paths)
        {
            fixture.ExtendedAttributes[path] = [new ExtendedAttribute("user.a", "1"u8.ToArray()), new ExtendedAttribute("user.b", ReadOnlyMemory<byte>.Empty)];
        }
    }
}
