using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Long;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Names.Links;
using Snip.Eza.Render.Rendering;
using static Snip.Eza.Render.UnitTests.Rendering.RenderingFixture;

namespace Snip.Eza.Render.UnitTests.Rendering;

/// <summary>Pins what <c>-X</c>, <c>-@</c>, <c>-M</c> and <c>--total-size</c> change in eza 0.23.5's Linux rows (measured).</summary>
[TestClass]
public sealed class DetailRenderingTests
{
    private static readonly EzaTheme Theme = EzaTheme.CreateDefault();
    private static readonly EntryMetadata Link = new(EntryKind.Symlink, 9) { UnixMode = (UnixFileMode)511, UserId = 0, UserName = "root", GroupId = 0, GroupName = "root" };

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Render_BrokenLink_PaintsDashesAndTheOrphanName(bool colour)
    {
        LongColumn[] columns = [LongColumn.Octal, LongColumn.Permissions, LongColumn.Size, LongColumn.Blocks, LongColumn.User, LongColumn.Group];
        ListedEntry entry = Entry("gone", Link.ShownByTarget(null));

        string output = Renderer(Linux(colour, columns)).Render([entry]);

        string dash = Theme["xx"].Paint("-");
        Assert.AreEqual(
            colour
                ? $"{Theme["oc"].Paint("----")} {Theme["xx"].Paint("----------")} {dash} {dash} {dash} {dash} {Theme["or"].Paint("gone")}\n"
                : "---- ---------- - - - - gone\n",
            output);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Render_EntryWithAttributes_MarksItsPermissions(bool colour)
    {
        EntryMetadata metadata = new(EntryKind.File, 5) { UnixMode = (UnixFileMode)420, ExtendedAttributes = [new ExtendedAttribute("user.a", ReadOnlyMemory<byte>.Empty)] };
        ListedEntry[] entries = [Entry("a", metadata), Entry("b", metadata with { ExtendedAttributes = [] })];

        string[] lines = Renderer(Linux(colour, [LongColumn.Permissions])).Render(entries).Split('\n');

        StringAssert.Contains(lines[0], "@");
        StringAssert.EndsWith(lines[1], "  b");
        Assert.AreEqual(colour, lines[0].Contains(E, StringComparison.Ordinal));
    }

    [TestMethod]
    public void Render_LinkToADevice_PaintsMajorAndMinorAndNoBlocks()
    {
        ListedEntry entry = Entry("null", Link.ShownByTarget(new EntryMetadata(EntryKind.CharacterDevice, 0) { DeviceMajor = 1, DeviceMinor = 3 }));

        string output = Renderer(Linux(colour: true, [LongColumn.Size, LongColumn.Blocks])).Render([entry]);

        StringAssert.StartsWith(output, $"{E}[1;32m1{E}[90m,{E}[0m{E}[32m3{E}[0m {E}[1;90m-{E}[0m ");
    }

    [TestMethod]
    public void Render_MountedDirectory_IsPaintedAsAMountPoint()
    {
        ListedEntry entry = Entry("mnt", new EntryMetadata(EntryKind.Directory, 0));
        entry = entry with { Name = entry.Name with { IsMountPoint = true } };

        string output = Renderer(new RenderSettings(EntryLayout.OneLine, NameSettings.Default) { Colours = DefaultColours() }).Render([entry]);

        Assert.AreEqual($"{E}[1;4;34mmnt{E}[0m\n", output);
    }

    [TestMethod]
    public void RenderLong_LinesBelow_StartWhereTheNameDoes()
    {
        ListedEntry entry = Entry("a", new EntryMetadata(EntryKind.Directory, 12_345) { HoldsTotals = true });
        LongEntry[] entries = [new(entry, new GridCell("a", 1)) { LinesBelow = [new GridCell("└── x", 5)] }];

        string output = Renderer(Linux(colour: false, [LongColumn.Size])).RenderLong(entries);

        Assert.AreEqual("12k a\n    └── x\n", output);
    }

    [TestMethod]
    [DataRow(EntryLayout.OneLine, 80UL)]
    [DataRow(EntryLayout.Grid, null)]
    public void Render_LinksOneToALine_ShowTheirTargets(EntryLayout layout, ulong? width)
    {
        string output = Renderer(new RenderSettings(layout, NameSettings.Default) { Colours = DefaultColours(), Width = width }).Render(Links());

        Assert.AreEqual(
            $"{E}[36mlb{E}[0m {E}[31m->{E}[0m {E}[4;31mnope/gone{E}[0m\n"
            + $"{E}[36mlproc{E}[0m {E}[1;90m->{E}[0m {E}[36m/{E}[1;4;34mproc{E}[0m\n"
            + $"{E}[36mlx{E}[0m {E}[1;90m->{E}[0m {E}[1;32mx.sh{E}[0m\n",
            output);
    }

    [TestMethod]
    public void Render_LinksInTheGrid_ShowNoTargetAndPaintABrokenOneAsAnOrphan()
    {
        RenderSettings settings = new(EntryLayout.Grid, NameSettings.Default with { Classify = true }) { Colours = DefaultColours(), Width = 80 };

        string output = Renderer(settings).Render(Links());

        Assert.AreEqual($"{E}[31mlb{E}[0m@  {E}[36mlproc{E}[0m@  {E}[36mlx{E}[0m@\n", output);
    }

    [TestMethod]
    [DataRow(0UL, "-  lb    -  lproc    -  lx\n")]
    [DataRow(2UL, "- lb -> nope/gone\n- lproc -> /proc\n- lx -> x.sh\n")]
    public void Render_LinksInGridDetails_ShowTheirTargetsOnlyInTheLongTableItFallsBackTo(ulong minimumRows, string expected)
    {
        RenderSettings settings = Linux(colour: false, [LongColumn.Size]) with { LongGrid = true, Width = 80, MinimumGridRows = minimumRows };

        string output = Renderer(settings).Render(Links());

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void Render_LinkTargetNamedByLsColors_IsPaintedAsAFileOfItsOwnLastName()
    {
        ListedEntry[] entries = [WithTarget("lch", new LinkTarget("lf", EntryKind.File, false)), WithTarget("lf", new LinkTarget("sub/a.txt", EntryKind.File, false))];
        RenderSettings settings = new(EntryLayout.OneLine, NameSettings.Default) { Colours = ColourScheme.Create("*.txt=32", null, null) };

        string output = Renderer(settings).Render(entries);

        Assert.AreEqual(
            $"{E}[36mlch{E}[0m {E}[1;90m->{E}[0m lf\n{E}[36mlf{E}[0m {E}[1;90m->{E}[0m {E}[36msub/{E}[32ma.txt{E}[0m\n",
            output);
    }

    [TestMethod]
    public void Render_WindowsLinkTarget_FollowsWindowsPathRules()
    {
        RenderSettings settings = new(EntryLayout.OneLine, NameSettings.Default) { Colours = DefaultColours(), Windows = true };

        string output = Renderer(settings).Render([WithTarget("lf", new LinkTarget(@"sub\a.txt", EntryKind.File, false))]);

        Assert.AreEqual($"{E}[36mlf{E}[0m {E}[1;90m->{E}[0m {E}[36msub\\{E}[0ma.txt\n", output);
    }

    // As eza 0.23.5 printed them on Linux.
    private static ListedEntry[] Links() =>
    [
        WithTarget("lb", new LinkTarget("nope/gone", EntryKind.File, true)),
        WithTarget("lproc", new LinkTarget("/proc", EntryKind.Directory, false) { IsMountPoint = true }),
        WithTarget("lx", new LinkTarget("x.sh", EntryKind.File, false) { IsExecutable = true }),
    ];

    private static ListedEntry WithTarget(string name, LinkTarget target)
    {
        ListedEntry entry = Entry(name, Link);
        return entry with { Name = entry.Name with { LinkTarget = target } };
    }

    private static ListedEntry Entry(string name, EntryMetadata metadata) => new(new EntryName(name, metadata.Kind, "/t/" + name, "/t/" + name), metadata);

    private static RenderSettings Linux(bool colour, LongColumn[] columns) =>
        new(EntryLayout.Long, NameSettings.Default) { Columns = columns, Colours = colour ? DefaultColours() : null };
}
