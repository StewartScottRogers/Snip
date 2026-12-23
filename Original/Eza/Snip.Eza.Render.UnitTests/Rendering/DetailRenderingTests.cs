using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Long;
using Snip.Eza.Render.Names;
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
    [DataRow(AbsoluteMode.Follow, AbsoluteMode.Off)]
    [DataRow(AbsoluteMode.On, AbsoluteMode.On)]
    public void ForBrokenLink_DropsTheHyperlinkAndTheResolvedPath(AbsoluteMode mode, AbsoluteMode expected)
    {
        NameSettings settings = (NameSettings.Default with { Hyperlink = true, Absolute = mode }).ForBrokenLink();

        Assert.IsFalse(settings.Hyperlink);
        Assert.AreEqual(expected, settings.Absolute);
    }

    [TestMethod]
    [DataRow(false, "36")]
    [DataRow(true, "")]
    public void LeadingStyleOf_Name_IsPlainAfterAnIcon(bool icons, string foreground)
    {
        RenderSettings settings = new(EntryLayout.OneLine, NameSettings.Default with { ShowIcons = icons }) { Colours = DefaultColours() };

        AnsiStyle style = Renderer(settings).LeadingStyleOf(Entry("l", Link));

        Assert.AreEqual(foreground.Length == 0 ? AnsiStyle.Plain : Theme["ln"], style);
    }

    private static ListedEntry Entry(string name, EntryMetadata metadata) => new(new EntryName(name, metadata.Kind, "/t/" + name, "/t/" + name), metadata);

    private static RenderSettings Linux(bool colour, LongColumn[] columns) =>
        new(EntryLayout.Long, NameSettings.Default) { Columns = columns, Colours = colour ? DefaultColours() : null };
}
