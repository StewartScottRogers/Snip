using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Scale;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Long;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;
using static Snip.Eza.Render.UnitTests.Rendering.RenderingFixture;

namespace Snip.Eza.Render.UnitTests.Rendering;

/// <summary>Pins <see cref="LongCells"/>: each column's text and style.</summary>
[TestClass]
public sealed class LongCellsTests
{
    private static readonly LongColumn[] Every = Enum.GetValues<LongColumn>();
    private static readonly EzaTheme Theme = EzaTheme.CreateDefault();

    [TestMethod]
    public void Row_EveryColumnUncoloured_FormatsEachColumnPlainly()
    {
        ListedEntry entry = UnixFile() with
        {
            SecurityContext = "ctx",
            Language = new GridCell("Rust", 4),
            CodeLines = new GridCell("7", 1),
            CodePercent = new GridCell("50.0%", 5),
            GitStatus = new GridCell("-M", 2),
            GitRepository = new GridCell("main", 4),
        };

        IReadOnlyList<GridCell> row = Cells(Unix(colour: false), entry).Row(entry);

        string[] expected = ["42", "0754", ".rwxr-xr--", "2", "1.0k", "Rust", "7", "50.0%", "4.1k", "alice", "staff", "-", "ctx", " 1 Dec 09:30", " 2 Dec 09:30", " 3 Dec 09:30", " 4 Dec 09:30", "-M", "main"];
        CollectionAssert.AreEqual(expected, row.Select(cell => cell.Text).ToArray());
        Assert.AreEqual(12, row[13].DisplayWidth);
    }

    [TestMethod]
    public void Row_EveryColumnColoured_PaintsEachColumnInItsKey()
    {
        ListedEntry entry = UnixFile();

        IReadOnlyList<GridCell> row = Cells(Unix(colour: true), entry).Row(entry);

        Assert.AreEqual(Theme["in"].Paint("42"), row[0].Text);
        Assert.AreEqual(Theme["oc"].Paint("0754"), row[1].Text);
        Assert.AreEqual(Theme["lm"].Paint("2"), row[3].Text);
        Assert.AreEqual(Theme["nk"].Paint("1.0k"), row[4].Text);
        Assert.AreEqual(Theme["nk"].Paint("4.1k"), row[8].Text);
        Assert.AreEqual(Theme["uu"].Paint("alice"), row[9].Text);
        Assert.AreEqual(Theme["gu"].Paint("staff"), row[10].Text);
        Assert.AreEqual("-", row[11].Text);
        Assert.AreEqual(Theme["da"].Paint(" 1 Dec 09:30"), row[13].Text);
    }

    [TestMethod]
    public void Row_RootOwnedEntryOfAnotherUser_PaintsRootStyles()
    {
        ListedEntry entry = UnixFile() with { Metadata = UnixFile().Metadata with { UserId = 0, GroupId = 0, LinkCount = 1, UnixMode = null } };
        RenderSettings settings = Unix(colour: true) with { CurrentUserId = 1000, CurrentGroupIds = [5] };

        IReadOnlyList<GridCell> row = Cells(settings, entry).Row(entry);

        Assert.AreEqual(Theme["oc"].Paint("-"), row[1].Text);
        Assert.AreEqual(Theme["lc"].Paint("1"), row[3].Text);
        Assert.AreEqual(Theme["uR"].Paint("alice"), row[9].Text);
        Assert.AreEqual(Theme["gR"].Paint("staff"), row[10].Text);
    }

    [TestMethod]
    public void Row_EntryWithoutOwnersOrDates_PaintsTheirFallbacks()
    {
        ListedEntry entry = new(new EntryName("d", EntryKind.Directory, "/d", "/d"), new EntryMetadata(EntryKind.Directory, 0));
        RenderSettings settings = Unix(colour: true) with { Columns = [LongColumn.Group, LongColumn.Blocks, LongColumn.Changed, LongColumn.Links] };

        IReadOnlyList<GridCell> row = Cells(settings, entry).Row(entry);

        Assert.AreEqual(Theme["xx"].Paint("-"), row[0].Text);
        Assert.AreEqual(Theme["xx"].Paint("-"), row[1].Text);
        Assert.AreEqual(Theme["da"].Paint("-"), row[2].Text);
        Assert.AreEqual(Theme["lc"].Paint("-"), row[3].Text);
    }

    [TestMethod]
    public void Row_Device_PaintsMajorAndMinorApart()
    {
        ListedEntry entry = new(new EntryName("tty", EntryKind.CharacterDevice, "/tty", "/tty"), new EntryMetadata(EntryKind.CharacterDevice, 0) { DeviceMajor = 4, DeviceMinor = 1 });
        RenderSettings settings = Unix(colour: true) with { Columns = [LongColumn.Size] };

        GridCell size = Cells(settings, entry).Row(entry)[0];

        Assert.AreEqual(new GridCell($"{E}[1;32m4{E}[90m,{E}[0m{E}[32m1{E}[0m", 3), size);
    }

    [TestMethod]
    public void Row_BinaryFormat_CountsMagnitudeIn1024s()
    {
        ListedEntry thousand = UnixFile() with { Metadata = UnixFile().Metadata with { Length = 1000 } };
        RenderSettings settings = Unix(colour: true) with { Columns = [LongColumn.Size], SizeFormat = SizeFormat.Binary };

        GridCell size = Cells(settings, thousand).Row(thousand)[0];

        Assert.AreEqual(Theme["nb"].Paint("1000"), size.Text);
    }

    [TestMethod]
    [DataRow(true, "5,063")]
    [DataRow(false, "5063")]
    public void Row_BytesFormat_GroupsDigitsOnWindowsOnly(bool windows, string expected)
    {
        ListedEntry entry = UnixFile() with { Metadata = UnixFile().Metadata with { Length = 5063, AllocatedBytes = 5063 } };
        RenderSettings settings = Unix(colour: false) with { Columns = [LongColumn.Size, LongColumn.Blocks], SizeFormat = SizeFormat.Bytes, Windows = windows };

        IReadOnlyList<GridCell> row = Cells(settings, entry).Row(entry);

        CollectionAssert.AreEqual(new[] { expected, expected }, row.Select(cell => cell.Text).ToArray());
    }

    [TestMethod]
    public void Row_GradientScale_ShadesSizesAndDatesAcrossTheListing()
    {
        ListedEntry small = UnixFile() with { Metadata = UnixFile().Metadata with { Length = 10 } };
        ListedEntry large = UnixFile();
        RenderSettings settings = Unix(colour: true) with
        {
            Columns = [LongColumn.Size, LongColumn.Modified],
            Scale = new ColourScale(ColourScaleFields.All, ColourScaleMode.Gradient, MinimumLuminance.Default, DefaultColours()),
        };

        LongCells cells = Cells(settings, small, large);
        IReadOnlyList<GridCell> row = cells.Row(large);

        ColourScale scale = settings.Scale!;
        Assert.AreEqual(scale.SizeStyles(1, 1000, 10, 1000).Number.Paint("1.0k"), row[0].Text);
        long time = large.Metadata.Modified!.Value.UtcTicks;
        Assert.AreEqual(scale.DateStyle(time, time, time).Paint(" 1 Dec 09:30"), row[1].Text);
    }

    private static LongCells Cells(RenderSettings settings, params ListedEntry[] entries) =>
        new(settings, new TimestampFormatter(Clock), entries);

    private static RenderSettings Unix(bool colour) =>
        new(EntryLayout.Long, NameSettings.Default)
        {
            Columns = Every,
            Colours = colour ? DefaultColours() : null,
            CurrentUserId = 1000,
            CurrentGroupIds = [20],
        };

    private static ListedEntry UnixFile()
    {
        DateTimeOffset first = new(2026, 12, 1, 9, 30, 0, TimeSpan.Zero);
        EntryMetadata metadata = new(EntryKind.File, 1000)
        {
            Inode = 42,
            UnixMode = (UnixFileMode)0b111_101_100,
            LinkCount = 2,
            AllocatedBytes = 4096,
            UserId = 1000,
            UserName = "alice",
            GroupId = 20,
            GroupName = "staff",
            Modified = first,
            Changed = first.AddDays(1),
            Created = first.AddDays(2),
            Accessed = first.AddDays(3),
        };
        return new ListedEntry(new EntryName("f", EntryKind.File, "/f", "/f"), metadata);
    }
}
