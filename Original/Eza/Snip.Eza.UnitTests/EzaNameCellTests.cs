using Snip.Eza.Metadata;
using Snip.Eza.Render.Names;

namespace Snip.Eza;

/// <summary>
/// Pins what <c>snip list</c> prints before and after an entry's name in colour - branches, icon, FILE parent and a link's
/// target - to the bytes eza 0.23.5 was measured to print with <c>--color=always</c> on Linux and Windows (ADR-0237).
/// </summary>
[TestClass]
public sealed class EzaNameCellTests
{
    private const string Escape = "\u001b";
    private const string Reset = Escape + "[0m";
    private const string Branch = Escape + "[1;90m";
    private const string Folder = Escape + "[34m\uE5FF ";
    private const string Source = Escape + "[34m\U000F08DE ";
    private const string Code = Escape + "[33m\uE68B ";
    private const string Arrow = " " + Branch + "->" + Reset + " ";
    private const string BrokenArrow = " " + Escape + "[31m->" + Reset + " ";
    private const string BrokenTarget = Escape + "[4;31m";
    private static readonly string[] Coloured = ["--color=always", "--no-quotes"];
    private static readonly string[] NameOnly = ["-l", "--no-permissions", "--no-filesize", "--no-user", "--no-time"];
    private static readonly char Separator = Path.DirectorySeparatorChar;

    [TestMethod]
    public void Run_TreeWithIconsInColour_SwitchesFromTheBranchToTheIconToTheName()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run([.. Coloured, "-T", "--icons=always", fixture.PathOf("src")]);

        Assert.AreEqual(
            $"{Source}{Parent(fixture.Root)}{Escape}[1;34msrc{Reset}\n"
            + $"{Branch}├── {Reset}{Code}{Escape}[1mmain.rs{Reset}\n"
            + $"{Branch}└── {Reset}{Folder}{Escape}[1msub{Reset}\n"
            + $"{Branch}    └── {Reset}{Code}{Escape}[1mlib.rs{Reset}\n",
            output);
    }

    [TestMethod]
    [DataRow("-1")]
    [DataRow("-1", "-l", "--no-permissions", "--no-filesize", "--no-user", "--no-time")]
    public void Run_FileWithAParentAndIconsInColour_PaintsTheParentAfterTheIcon(params string[] view)
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run([.. Coloured, .. view, "--icons=always", "-d", fixture.PathOf("a.txt"), fixture.PathOf("src")]);

        Assert.AreEqual($"\uF15C {Parent(fixture.Root)}{Reset}a.txt\n{Source}{Parent(fixture.Root)}{Escape}[1;34msrc{Reset}\n", output);
    }

    [TestMethod]
    public void Run_FileWithAParentIconAndHyperlink_LinksTheNameAlone()
    {
        using EzaFixture fixture = new();
        string real = new Tree.FileSystemDirectorySource((_, _) => new EntryMetadata(EntryKind.File, 0)).IdentityOf(fixture.PathOf("src"));

        (_, string output, _) = fixture.Run([.. Coloured, "-1d", "--icons=always", "--hyperlink=always", fixture.PathOf("src")]);

        Assert.AreEqual($"{Source}{Parent(fixture.Root)}{Reset}{FileHyperlink.Open(real)}{Escape}[1;34msrc{Reset}{FileHyperlink.Close}\n", output);
    }

    [TestMethod]
    public void Run_FileWithAParentInGridDetails_KeepsTheParent()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run([.. NameOnly, "-G", "-w", "1000", "--no-quotes", fixture.PathOf("a.txt"), fixture.PathOf("big.bin")]);

        Assert.AreEqual($" {fixture.PathOf("a.txt")}     {fixture.PathOf("big.bin")}\n", output);
    }

    [TestMethod]
    [DataRow("-1")]
    [DataRow("-l", "--no-permissions", "--no-filesize", "--no-user", "--no-time")]
    [DataRow("-l", "-G", "--no-permissions", "--no-filesize", "--no-user", "--no-time")]
    public void Run_Links_ShowTheirTargets(params string[] view)
    {
        using EzaFixture fixture = new() { Windows = false };
        AddLinks(fixture);

        (_, string output, _) = fixture.Run([.. Coloured, .. view, "--classify=always", fixture.PathOf("src")]);

        Assert.AreEqual(
            $"{Escape}[36mmain.rs{Reset}{BrokenArrow}{BrokenTarget}nope/gone{Reset}\n"
            + $"{Escape}[36msub{Reset}{Arrow}{Escape}[36m../{Escape}[1;34mempty{Reset}/\n",
            output);
    }

    [TestMethod]
    public void Run_LinkWithAnIconInATree_KeepsBranchIconAndArrowApart()
    {
        using EzaFixture fixture = new() { Windows = false };
        AddLinks(fixture);

        (_, string output, _) = fixture.Run([.. Coloured, "-T", "--icons=always", "-I", "sub", fixture.PathOf("src")]);

        Assert.EndsWith($"\n{Branch}└── {Reset}{Escape}[36m\uE68B main.rs{Reset}{BrokenArrow}{BrokenTarget}nope/gone{Reset}\n", output);
    }

    [TestMethod]
    public void Run_LongViewOfLinks_PrintsTheLinksOwnFactsAndItsTarget()
    {
        using EzaFixture fixture = new() { Windows = false };
        AddLinks(fixture);

        (_, string output, _) = fixture.Run("-l", "--no-user", "--no-time", fixture.PathOf("src"));

        Assert.AreEqual("lrwxrwxrwx - main.rs -> nope/gone\nlrwxrwxrwx - sub -> ../empty\n", output);
    }

    [TestMethod]
    public void Run_LinksWithDereferenceOrInTheGrid_ShowNoTarget()
    {
        using EzaFixture fixture = new() { Windows = false };
        AddLinks(fixture);

        (_, string dereferenced, _) = fixture.Run([.. Coloured, "-1X", fixture.PathOf("src")]);
        (_, string grid, _) = fixture.Run([.. Coloured, "-w", "80", "--classify=always", fixture.PathOf("src")]);

        Assert.AreEqual($"{Escape}[31mmain.rs{Reset}\n{Escape}[36msub{Reset}\n", dereferenced);
        Assert.AreEqual($"{Escape}[31mmain.rs{Reset}@  {Escape}[36msub{Reset}@\n", grid);
    }

    [TestMethod]
    public void Run_LinkToAMountedDirectory_PaintsTheTargetAsAMountPointAndPrintsTheMountAfterIt()
    {
        using EzaFixture fixture = new() { Windows = false };
        AddLinks(fixture);
        string real = new Tree.FileSystemDirectorySource((_, _) => new EntryMetadata(EntryKind.File, 0)).IdentityOf(fixture.PathOf("src", "sub"));
        fixture.MountPoints.Add(new MountPoint(real, "disk", "ext4"));

        (_, string output, _) = fixture.Run([.. Coloured, .. NameOnly, "-M", "-I", "main.rs", fixture.PathOf("src")]);

        Assert.AreEqual($"{Escape}[36msub{Reset}{Arrow}{Escape}[36m../{Escape}[1;4;34mempty{Reset} [disk (ext4)]\n", output);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_RealLinksOffWindows_ShowTheTargetsTheyStore()
    {
        using EzaFixture fixture = new();
        string links = fixture.PathOf("empty");
        File.CreateSymbolicLink(Path.Join(links, "l1"), "l2");
        File.CreateSymbolicLink(Path.Join(links, "l2"), "l1");
        File.CreateSymbolicLink(Path.Join(links, "lf"), "../src/main.rs");
        File.CreateSymbolicLink(Path.Join(links, "lsl"), "../src/");

        // Through the running process's own readers.
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = new EzaCommand().Run(new([.. NameOnly, "--color=always", "--classify=always", links], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            $"{Escape}[36ml1{Reset}{BrokenArrow}{BrokenTarget}l2{Reset}\n"
            + $"{Escape}[36ml2{Reset}{BrokenArrow}{BrokenTarget}l1{Reset}\n"
            + $"{Escape}[36mlf{Reset}{Arrow}{Escape}[36m../src/{Escape}[1;33mmain.rs{Reset}\n"
            + $"{Escape}[36mlsl{Reset}{Arrow}{Escape}[36m../{Escape}[1;34msrc{Reset}/\n",
            output.ToString());
    }

    private static string Parent(string directory) => $"{Escape}[36m{directory}{Separator}";

    // src/main.rs reads as a broken link and src/sub as a link to a directory; -T does not enter it.
    private static void AddLinks(EzaFixture fixture)
    {
        fixture.AddLink(fixture.PathOf("src", "main.rs"), "nope/gone", null);
        fixture.AddLink(fixture.PathOf("src", "sub"), "../empty", new EntryMetadata(EntryKind.Directory, 0));
    }
}
