using System.Formats.Tar;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Actions.ItemInfo;

/// <summary>The "Item info" box of <c>i</c>. Of <see cref="FixtureTree"/>'s <c>/work/t</c> the listing shows big.bin, /a, link and /empty.</summary>
[TestClass]
public sealed class ItemInfoActionTests
{
    // The box is 80 wide in the middle of 90 columns, so its text starts 3 columns into it.
    private const int TextColumn = 8;

    [TestMethod]
    public void Info_OfAFile_ShowsItsNamePathTypeAndSizes()
    {
        SessionDriver driver = Listing().Type("i");

        string[] rows = driver.Rows(90, 24);

        Assert.AreEqual("     ┌────────────────────────────────── Item info ─────────────────────────────────┐", rows[6]);
        Assert.AreSequenceEqual(
            ["Name: big.bin", "Path: /work/t/big.bin", "Type: File", string.Empty, "   Disk usage: 68.4 KiB (70000 B)", "Apparent size: 68.4 KiB (70000 B)"],
            TextOf(rows, top: 6, count: 6));
        Assert.AreEqual('└', rows[17][5]);
    }

    [TestMethod]
    public void Info_OfADirectory_CallsItADirectory()
    {
        SessionDriver driver = Listing().Press(KeyKind.Down).Type("i");

        Assert.AreSequenceEqual(["Name: a", "Path: /work/t/a", "Type: Directory"], TextOf(driver.Rows(90, 24), top: 6, count: 3));
    }

    [TestMethod]
    public void Info_OfASymbolicLink_CallsItASymlink()
    {
        SessionDriver driver = Listing().Press(KeyKind.Down, KeyKind.Down).Type("i");

        Assert.AreSequenceEqual(["Name: link", "Path: /work/t/link", "Type: Symlink", string.Empty], TextOf(driver.Rows(90, 24), top: 6, count: 4));
    }

    [TestMethod]
    public void Info_OfASymbolicLinkWithItsTargetShown_HasATargetLine()
    {
        SessionDriver driver = Listing(new GduTuiOptions { ShowSymlinkTarget = true }).Press(KeyKind.Down, KeyKind.Down).Type("i");

        string[] rows = driver.Rows(90, 25);

        Assert.AreSequenceEqual(["Name: link", "Path: /work/t/link", "Type: Symlink", "Target: a/one.txt", string.Empty], TextOf(rows, top: 6, count: 5));
        Assert.AreEqual('└', rows[18][5]);
    }

    [TestMethod]
    public void Info_OfAFileOrADirectoryWithLinkTargetsShown_HasNoTargetLine()
    {
        SessionDriver driver = Listing(new GduTuiOptions { ShowSymlinkTarget = true }).Type("i");
        Assert.DoesNotContain("Target:", driver.All(90, 24));

        Assert.DoesNotContain("Target:", driver.Press(KeyKind.Down).All(90, 24));
    }

    [TestMethod]
    public void Info_OfAHardLinkedFile_ListsEveryLinkInTheTreeTheCountedOneFirst()
    {
        FixtureTree disk = new();
        disk.AddHardLink("/work/t/a/b/first", 80000, inode: 7);
        disk.AddHardLink("/work/t/second", 80000, inode: 7);
        disk.AddHardLink("/work/t/other", 90000, inode: 8);
        SessionDriver driver = new();
        driver.Session.List(new TreeLoadResult(disk.ScanWith(IncludeEverythingScanFilter.Instance, "/work/t").Root, null));

        // Listed by size: other, second, big.bin. A directory's files are counted before its directories, so second is.
        string[] rows = driver.Press(KeyKind.Down).Type("i").Rows(90, 30);

        Assert.AreEqual("second", driver.Session.Browser.SelectedItem!.Name);
        Assert.AreSequenceEqual(
            ["Apparent size: 78.1 KiB (80000 B)", string.Empty, "Hard-linked files:", "    /work/t/second", "    /work/t/a/b/first"],
            TextOf(rows, top: 7, count: 10)[5..]);
        Assert.IsTrue(driver.Session.Draw(90, 30)[18, TextColumn].Style.IsBold);
    }

    [TestMethod]
    public void Info_OfAnEntryThatIsNeitherFileNorLink_CallsItOther()
    {
        FixtureTree disk = new();
        disk.Add("/work/t/pipe", ScanEntryKind.Other, 100_000);
        SessionDriver driver = new();
        driver.Session.List(new TreeLoadResult(disk.ScanWith(IncludeEverythingScanFilter.Instance, "/work/t").Root, null));

        Assert.Contains("Type: Other", driver.Type("i").All(90, 24));
    }

    [TestMethod]
    public void Info_OfOneOfSeveralRoots_NamesItByItsBaseName()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t", "/work/u").Type("i");

        Assert.AreSequenceEqual(["Name: t", "Path: /work/t", "Type: Directory"], TextOf(driver.Rows(90, 24), top: 6, count: 3));
    }

    [TestMethod]
    public void Info_InAZipArchive_NamesTheKindsOfTheArchive()
    {
        using TemporaryArchiveTree tree = new();
        SessionDriver driver = new(new GduTuiOptions { DirectorySeparator = Path.DirectorySeparatorChar });
        driver.Session.List(new TreeLoadResult(tree.Scan(), null));
        SelectNamed(driver, "a.zip");

        Assert.Contains("Type: ZipDirectory", driver.Type("i").All(90, 24));
        driver.Type("i").Press(KeyKind.Enter);
        SelectNamed(driver, "plain");
        Assert.Contains("Type: ZipFile", driver.Type("i").All(90, 24));
    }

    [TestMethod]
    public void Info_InATarArchive_NamesTheKindsOfTheArchive()
    {
        string top = Directory.CreateTempSubdirectory("snip-gdu-item-info-").FullName;
        string archive = Path.Combine(top, "a.tar");
        try
        {
            using (FileStream bytes = File.Create(archive))
            using (TarWriter tar = new(bytes))
            {
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "plain") { DataStream = new MemoryStream(new byte[5]) });
            }

            SessionDriver driver = new(new GduTuiOptions { DirectorySeparator = Path.DirectorySeparatorChar });
            driver.Session.List(new TreeLoadResult(TemporaryArchiveTree.Scan(IncludeEverythingScanFilter.Instance, [top]).Root, null));

            Assert.Contains("Type: TarDirectory", driver.Type("i").All(90, 24));
            driver.Type("i").Press(KeyKind.Enter);
            Assert.Contains("Type: TarFile", driver.Press(KeyKind.Down).Type("i").All(90, 24));
        }
        finally
        {
            File.Delete(archive);
            Directory.Delete(top);
        }
    }

    [TestMethod]
    public void Info_OfAHostileNameAndLinkTarget_DrawsNoControlCharacter()
    {
        const string Hostile = "x\u001b]0;title\u0007\u001b[2J\u009b31m\r\n[red]y";
        SessionDriver driver = new(new GduTuiOptions { ShowSymlinkTarget = true });
        ScanEntry entry = new(Hostile, "/" + Hostile, ScanEntryKind.SymbolicLink, 1, 1, FixtureTree.Modified);

        ItemInfoText text = ItemInfoText.Of(driver.Session, new DiskFile(Hostile, entry) { SymlinkTarget = Hostile });

        string[] lines = [.. text.Lines.Select(line => string.Concat(line.Cells.Select(cell => cell.Text)))];
        Assert.IsFalse(lines.Any(line => line.Any(char.IsControl)));
        Assert.AreEqual("Name: x]0;title[2J31m[red]y", lines[0]);
        Assert.AreEqual("Target: x]0;title[2J31m[red]y", lines[3]);
    }

    [TestMethod]
    [DataRow('i')]
    [DataRow('q')]
    [DataRow('\u001b')]
    public void Info_IQOrEscape_ClosesTheBox(char key)
    {
        SessionDriver driver = Listing().Type("i");

        _ = key == '\u001b' ? driver.Press(KeyKind.Escape) : driver.Type(key.ToString());

        Assert.DoesNotContain("Item info", driver.All(90, 24));
        Assert.IsNull(driver.Session.Outcome);
    }

    [TestMethod]
    public void Info_UpAndDown_ShowTheItemTheySelect()
    {
        SessionDriver driver = Listing().Type("i").Type("j");
        Assert.Contains("Name: a", driver.All(90, 24));

        Assert.Contains("Name: big.bin", driver.Press(KeyKind.Up).All(90, 24));
        Assert.AreEqual("big.bin", driver.Session.Browser.SelectedItem!.Name);
    }

    [TestMethod]
    public void Info_KeysTheListingDoesNotGet_ChangeNothing()
    {
        SessionDriver driver = Listing().Type("i?Gg").Press(KeyKind.End, KeyKind.PageDown, KeyKind.Enter);

        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
        Assert.DoesNotContain("gdu help", driver.All(90, 40));
        Assert.Contains("Name: big.bin", driver.All(90, 24));
    }

    [TestMethod]
    public void Info_OpeningADirectory_KeepsTheBoxUntilTheNextKey()
    {
        SessionDriver driver = Listing().Press(KeyKind.Down).Type("il");
        Assert.AreEqual("/work/t/a", driver.Session.Browser.CurrentPath);
        Assert.Contains("Name: a", driver.All(90, 24));

        // On the /.. row the box is about the directory above.
        Assert.Contains("Name: t", driver.Type("x").All(90, 24));
        Assert.Contains("Name: b", driver.Press(KeyKind.Down).All(90, 24));
        Assert.Contains("Name: t", driver.Press(KeyKind.Up).All(90, 24));
    }

    [TestMethod]
    public void Info_CapitalQ_Quits()
    {
        SessionDriver driver = Listing().Type("iQ");

        Assert.AreSequenceEqual(["/work/t"], driver.Session.Outcome!.PrintedLines);
    }

    [TestMethod]
    public void Info_CtrlC_EndsTheUiAsOverTheListing()
    {
        SessionDriver driver = Listing().Type("i").Press(KeyKind.Interrupt);

        Assert.IsNotNull(driver.Session.Outcome);
    }

    [TestMethod]
    public void Info_WithNothingListedAnyMore_LeavesTheKeys()
    {
        SessionDriver driver = Listing().Type("i");
        driver.Session.Browser.Leave();

        driver.Press(KeyKind.Down);

        Assert.Contains("Name: big.bin", driver.All(90, 24));
    }

    [TestMethod]
    public void Info_OnTheParentRow_IsAboutTheDirectoryAbove()
    {
        SessionDriver driver = Listing().Press(KeyKind.Down).Type("li");

        Assert.AreSequenceEqual(["Name: t", "Path: /work/t", "Type: Directory"], TextOf(driver.Rows(90, 24), top: 6, count: 3));
    }

    [TestMethod]
    public void Info_InAnEmptyDirectoryScannedByItself_ShowsNoBox()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t/empty").Type("i");

        Assert.DoesNotContain("Item info", driver.All(90, 24));
    }

    [TestMethod]
    public void Info_WithNoRowLeft_KeepsTheBox()
    {
        SessionDriver driver = Listing().Type("i");
        driver.Session.Browser.Show(FixtureTree.Scan("/work/t/empty"));

        driver.Type("x");

        Assert.Contains("Name: big.bin", driver.All(90, 24));
    }

    [TestMethod]
    public void Info_InATerminalLowerThanTheBox_CutsItsTopAndBottom()
    {
        SessionDriver driver = Listing().Type("i");

        string[] rows = driver.Rows(90, 8);

        // Twelve rows in eight: two are lost above, so the first text is in row 1.
        Assert.AreEqual("Name: big.bin", TextOf(rows, top: -2, count: 1)[0]);
    }

    private static SessionDriver Listing(GduTuiOptions? options = null) => SessionDriver.Showing(options, "/work/t");

    private static void SelectNamed(SessionDriver driver, string name)
    {
        driver.Type("g");
        while (driver.Session.Browser.SelectedItem?.Name != name)
        {
            driver.Press(KeyKind.Down);
        }
    }

    // The text starts below the border and two rows of space.
    private static string[] TextOf(string[] rows, int top, int count) =>
        [.. rows.Skip(top + 3).Take(count).Select(row => row.Length <= TextColumn ? string.Empty : row[TextColumn..Math.Min(row.Length, 82)].TrimEnd())];
}
