using System.Formats.Tar;
using System.IO.Compression;
using System.Runtime.Versioning;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Browses archives (<c>--archive-browsing</c>) in the terminal UIs of <c>snip disk</c> and the pinned gdu 6.0.0 side by side, and
/// compares their screens as <see cref="GduScreenDifferentialTests"/> does. Inconclusive when gdu is not installed.
/// </summary>
/// <remarks>
/// Not compared: <c>o</c> on an item in an archive, which gdu hands to the system's opener and snip refuses (ADR-0346), and
/// deleting and emptying the archive file itself, as no key that changes the disk is ever sent to gdu here.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
[OSCondition(OperatingSystems.Windows)]
[SupportedOSPlatform("windows")]
public sealed class GduArchiveScreenDifferentialTests
{
    private static readonly TerminalSize Size = new(Columns: 160, Rows: 24);

    // The archives name the real files t/other and t/inner/nasal.txt, too.
    private static readonly FixtureTreeBuilder Tree = new FixtureTreeBuilder()
        .AddFileOfSize("t/other", 90_000)
        .AddFileOfSize("t/inner/nasal.txt", 20_000)
        .AddFile("t/a.zip", Zip(("inner/nasal.txt", 5_000), ("inner/deeper/x", 3_000), ("main.c", 9_000), ("../other", 40_000), ("/abs", 700), ("in.zip", 12_000)))
        .AddFile("t/b.tar.gz", TarGz(("inner/nasal.txt", 5_000), ("main.c", 9_000), ("../../other", 40_000)))
        .AddFile("t/cut.zip", Zip(("lost", 60_000))[..^9])
        .AddFile("t/empty.tar", string.Empty)
        .AddFile("t/hostile.zip", Zip(("esc\u001b]0;title\u0007x", 1_000), ("sgr\u001b[31mred", 2_000), ("line\nbreak", 3_000), ("back\rreturn", 4_000), ("tab\tbed", 5_000), ("c1\u009b31mx", 6_000), ("turned\u202eover", 7_000), ("[red]tag", 8_000), ("wide\u4e2d\u6587", 9_000), ("dir\u001b[2J/f", 10_000)));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("a.zip", "in.zip")]
    [DataRow("b.tar.gz", "main.c")]
    public async Task Archive_Opened_LooksAsGdu(string archive, string item)
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("b.tar.gz");
        await SelectAsync(screens, archive);
        await screens.PressAsync("enter", item);
        await screens.PressAsync("n", "Sorting by: name asc");
        await screens.PressAsync("c", "   1 main.c");
        await screens.PressAsync("m", " 2020-");
        await screens.PressAsync("s", "Sorting by: size asc");
        await screens.PressAsync("s", "Sorting by: size desc");
        await SelectAsync(screens, "/inner");
        await screens.PressAsync("enter", "nasal.txt");
        await screens.PressAsync("left", item);
        await screens.PressAsync("left", "hostile.zip");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Archive_KeysThatChangeOrStartSomething_AreRefusedAsGdu()
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("b.tar.gz");
        await SelectAsync(screens, "a.zip");
        await screens.PressAsync("enter", "main.c");
        await RefuseAllAsync(screens, "a.zip");
        await SelectAsync(screens, "other");
        await RefuseAllAsync(screens, "a.zip");
        await SelectAsync(screens, "/inner");
        await screens.PressAsync("enter", "nasal.txt");
        await RefuseAllAsync(screens, @"a.zip\inner");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Archive_Filtered_LooksAsGdu()
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("b.tar.gz");
        await SelectAsync(screens, "a.zip");
        await screens.PressAsync("enter", "main.c");
        await screens.PressAsync("/", "Name:");
        await screens.PressAsync("m", GduScreenText.Lacks("in.zip"), "a listing without in.zip");
        await screens.PressAsync("esc", "in.zip");
        await screens.PressAsync("T", "Type:");
        await screens.PressAsync("c", GduScreenText.Lacks("in.zip"), "a listing without in.zip");
        await screens.PressAsync("esc", "in.zip");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Archive_ScannedAgain_LooksAsGdu(bool inItsDirectory)
    {
        await using GduScreens screens = await StartAsync("-a", "t");
        await screens.ShowAsync("b.tar.gz");
        await SelectAsync(screens, "a.zip");
        await screens.PressAsync("enter", "main.c");
        if (inItsDirectory)
        {
            await SelectAsync(screens, "/inner");
            await screens.PressAsync("enter", "nasal.txt");
        }

        await screens.PressAsync("r", GduScreenText.Lacks(inItsDirectory ? "nasal.txt" : "main.c"), "an empty listing");
        await screens.PressAsync("left", inItsDirectory ? "main.c" : "b.tar.gz");
        if (inItsDirectory)
        {
            await screens.PressAsync("left", "b.tar.gz");
        }
        else
        {
            // What stood for the archive is a directory that could not be read, until all is scanned again.
            await screens.PressAsync("r", GduScreenText.Lacks("!  "), "the archive again");
        }

        await screens.QuitAsync("q");
    }

    /// <summary>What names hold cannot reach the terminal.</summary>
    [TestMethod]
    public async Task Archive_HostileNames_LookAsGdu()
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("b.tar.gz");
        await SelectAsync(screens, "hostile.zip");
        await screens.PressAsync("enter", "[red]tag");
        await SelectAsync(screens, "/dir");
        await screens.PressAsync("enter", GduScreenText.Lacks("[red]tag"), "the directory in the archive");
        await screens.PressAsync("left", "[red]tag");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Archive_EmptyAndDamagedAndInAnArchive_LookAsGdu()
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("cut.zip");
        await SelectAsync(screens, "empty.tar");
        await screens.PressAsync("enter", GduScreenText.Lacks("cut.zip"), "an empty archive");
        await RefuseAllAsync(screens, "empty.tar");
        await screens.PressAsync("left", "cut.zip");
        await screens.QuitAsync("q");
    }

    private static async Task RefuseAllAsync(GduScreens screens, string listed)
    {
        foreach ((string key, string text) in new[]
        {
            ("d", "Deletion is not supported in archives"),
            ("e", "Deletion is not supported in archives"),
            ("b", "Spawning shell is not supported in archives"),
            ("v", "Viewing content is not supported in archives"),
        })
        {
            await screens.PressInArchiveAsync(key, listed, text);
            await screens.PressAsync("enter", GduScreenText.Lacks(text), "no error");
        }
    }

    // Down from the top until the row is the selected one.
    private static async Task SelectAsync(GduScreens screens, string item)
    {
        await screens.PressUntilAsync("home", "down", GduScreenText.Selects(item), item + " selected");
    }

    private Task<GduScreens> StartAsync(params string[] arguments) =>
        GduScreens.StartAsync(new GduScreenCase(Tree, ["--archive-browsing", .. arguments]) { Size = Size }, TestContext.CancellationToken);

    private static byte[] Zip(params (string Path, int Size)[] entries)
    {
        using MemoryStream bytes = new();
        using (ZipArchive zip = new(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach ((string path, int size) in entries)
            {
                ZipArchiveEntry entry = zip.CreateEntry(path, CompressionLevel.NoCompression);
                entry.LastWriteTime = new DateTimeOffset(2020, 1, 2, 3, 4, 4, TimeSpan.Zero).AddDays(size / 100);
                using Stream content = entry.Open();
                content.Write(new byte[size]);
            }
        }

        return bytes.ToArray();
    }

    private static byte[] TarGz(params (string Path, int Size)[] entries)
    {
        using MemoryStream bytes = new();
        using (GZipStream gzip = new(bytes, CompressionLevel.Optimal, leaveOpen: true))
        using (TarWriter tar = new(gzip, TarEntryFormat.Pax, leaveOpen: true))
        {
            foreach ((string path, int size) in entries)
            {
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, path)
                {
                    ModificationTime = new DateTimeOffset(2020, 1, 2, 3, 4, 4, TimeSpan.Zero).AddDays(size / 100),
                    DataStream = new MemoryStream(new byte[size]),
                });
            }
        }

        return bytes.ToArray();
    }
}
