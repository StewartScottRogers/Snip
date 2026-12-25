using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Text.Colour;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Text;

/// <summary>gdu 6.0.0's <c>--show-symlink-target</c>, measured from the pinned Linux release to a pipe and on a pseudo-terminal with an empty <c>--config-file</c>: a link <c>v/sub/up</c> holding <c>../real.txt</c>.</summary>
[TestClass]
public sealed class SymlinkTargetTextTests
{
    private static readonly DateTimeOffset Epoch = new(2020, 5, 5, 0, 0, 0, TimeSpan.Zero);

    private static readonly ListingOptions Apparent = new() { ShowApparentSize = true };

    private static readonly TextListingOptions ApparentText = new() { ShowApparentSize = true };

    [TestMethod]
    public void Format_LinkWithTargetAndOptionOn_PrintsNameArrowAndTarget()
    {
        DiskFile link = Link("up", "../real.txt");

        string name = SymlinkTargetText.Format(link, "up", new TextListingOptions { ShowSymlinkTarget = true }, static text => "<" + text + ">");

        Assert.AreEqual("<up> -> ../real.txt", name);
    }

    [TestMethod]
    public void Format_OptionOff_PrintsTheNameAlone()
    {
        string name = SymlinkTargetText.Format(Link("up", "../real.txt"), "up", new TextListingOptions(), static text => "<" + text + ">");

        Assert.AreEqual("up", name);
    }

    [TestMethod]
    public void Format_FileWithoutTarget_PrintsTheNameAlone()
    {
        string name = SymlinkTargetText.Format(Link("real.txt", string.Empty), "real.txt", new TextListingOptions { ShowSymlinkTarget = true }, static text => "<" + text + ">");

        Assert.AreEqual("real.txt", name);
    }

    [TestMethod]
    public async Task Format_Directory_PrintsTheNameAlone()
    {
        DiskItem directory = (await new DirectoryScanner(new InMemoryScanTree().AddDirectory("/work/v"), IncludeEverythingScanFilter.Instance, new ScanOptions()).ScanAsync(["v"], CancellationToken.None)).Root!;

        string name = SymlinkTargetText.Format(directory, "/v", new TextListingOptions { ShowSymlinkTarget = true }, static text => "<" + text + ">");

        Assert.AreEqual("/v", name);
    }

    [TestMethod]
    public void Format_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SymlinkTargetText.Format(null!, "up", new TextListingOptions(), static text => text));
        Assert.ThrowsExactly<ArgumentNullException>(() => SymlinkTargetText.Format(Link("up", "x"), "up", null!, static text => text));
        Assert.ThrowsExactly<ArgumentNullException>(() => SymlinkTargetText.Format(Link("up", "x"), "up", new TextListingOptions(), null!));
    }

    [TestMethod]
    public async Task TextListing_ShowSymlinkTarget_PrintsLinkNameArrowAndTarget()
    {
        InMemoryScanTree tree = new InMemoryScanTree().AddLink("/work/v/sub/up", "../real.txt");

        string text = await InMemoryScanTree.FormatAsync(tree, Apparent, ApparentText with { ShowSymlinkTarget = true }, "v/sub");

        Assert.AreEqual("@      11 B up -> ../real.txt\n", text);
    }

    [TestMethod]
    public async Task TextListing_ShowSymlinkTargetWithNoPrefix_PrintsRawSizeThenNameArrowAndTarget()
    {
        InMemoryScanTree tree = new InMemoryScanTree().AddLink("/work/v/sub/up", "../real.txt");

        string text = await InMemoryScanTree.FormatAsync(tree, Apparent, ApparentText with { ShowSymlinkTarget = true, NoPrefix = true }, "v/sub");

        Assert.AreEqual("@        11 up -> ../real.txt\n", text);
    }

    [TestMethod]
    public async Task TextListing_WithoutShowSymlinkTarget_PrintsTheNameAlone()
    {
        InMemoryScanTree tree = new InMemoryScanTree().AddLink("/work/v/sub/up", "../real.txt");

        string text = await InMemoryScanTree.FormatAsync(tree, Apparent, ApparentText, "v/sub");

        Assert.AreEqual("@      11 B up\n", text);
    }

    [TestMethod]
    public async Task ColouredListing_ShowSymlinkTarget_PaintsTheLinkNameCyan()
    {
        InMemoryScanTree tree = new InMemoryScanTree().AddLink("/work/v/sub/up", "../real.txt");

        string text = await FormatColouredAsync(tree, ApparentText with { ShowSymlinkTarget = true });

        Assert.AreEqual("@      \u001b[33;1m11\u001b[0;22m B \u001b[36;1mup\u001b[0;22m -> ../real.txt\n", text);
    }

    [TestMethod]
    public async Task ColouredListing_ShowSymlinkTargetWithItemCount_PaintsTheLinkNameCyanAfterTheCount()
    {
        InMemoryScanTree tree = new InMemoryScanTree().AddLink("/work/v/sub/up", "../real.txt");

        string text = await FormatColouredAsync(tree, ApparentText with { ShowSymlinkTarget = true, ShowItemCount = true });

        Assert.AreEqual("@      \u001b[33;1m11\u001b[0;22m B           \u001b[31;1m1\u001b[0;22m \u001b[36;1mup\u001b[0;22m -> ../real.txt\n", text);
    }

    private static async Task<string> FormatColouredAsync(InMemoryScanTree tree, TextListingOptions textOptions)
    {
        ScanOutcome outcome = await new DirectoryScanner(tree, IncludeEverythingScanFilter.Instance, new ScanOptions { Sequential = true }).ScanAsync(["v/sub"], CancellationToken.None);
        DiskListing listing = DiskListingSelector.Select(outcome.Root!, Apparent with { DirectorySeparator = '/' });
        return string.Concat(ColouredTextListingFormatter.FormatLines(listing, textOptions, BoldColourText.Escaped));
    }

    private static DiskFile Link(string name, string target) =>
        new(name, new ScanEntry(name, "/work/v/" + name, ScanEntryKind.SymbolicLink, target.Length, 0, Epoch)) { SymlinkTarget = target };
}
