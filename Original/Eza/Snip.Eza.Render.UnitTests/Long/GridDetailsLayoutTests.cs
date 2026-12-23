using Snip.Eza.Render.Long;
using static Snip.Eza.Render.UnitTests.Long.LongFixture;

namespace Snip.Eza.Render.UnitTests.Long;

/// <summary>Pins <see cref="GridDetailsLayout"/> to the bytes eza 0.23.5 printed for <c>-l -G -w</c>.</summary>
[TestClass]
public sealed class GridDetailsLayoutTests
{
    private const string A = "-a---····6··4·Mar··2025··a.txt";
    private const string Big = "-a---·1.5M··4·Mar··2025··big.bin";
    private const string Ro = "-ar--····1··4·Mar··2025··ro.txt";
    private const string Sub = "d----····-··4·Mar··2025··sub";
    private const string Header = "Mode··Size·Date·Modified··Name";

    private static readonly string[] NineNames = ["a.txt", "big.bin", "c", "d", "e", "f", "g", "ro.txt", "sub"];

    [TestMethod]
    public void Render_WindowsFixtureAtTwoHundred_PutsEveryEntryOnOneLine()
    {
        string? text = GridDetailsLayout.Render(Windows(WindowsRows(), header: false), 200);

        Assert.AreEqual(Spaced($"{A}····{Big}····{Ro}····{Sub}\n"), text);
    }

    [TestMethod]
    public void Render_WindowsFixtureAtSeventy_FillsTwoColumnsFourSpacesApart()
    {
        string? text = GridDetailsLayout.Render(Windows(WindowsRows(), header: false), 70);

        Assert.AreEqual(Spaced($"{A}······{Ro}\n{Big}····{Sub}\n"), text);
    }

    [TestMethod]
    public void Render_WindowsFixtureAtSixty_FallsBackToOneColumn()
    {
        string? text = GridDetailsLayout.Render(Windows(WindowsRows(), header: false), 60);

        Assert.AreEqual(Spaced($"{A}\n{Big}\n{Ro}\n{Sub}\n"), text);
    }

    [TestMethod]
    public void Render_HeaderAtOneHundredFifty_PadsEveryHeaderAndNamesToTheHeader()
    {
        string? text = GridDetailsLayout.Render(Windows(WindowsRows(), header: true), 150);

        Assert.AreEqual(
            Spaced(
                $"{Header}·····{Header}·······{Header}······{Header}····\n" +
                "-a---····6··4·Mar··2025···a.txt····-a---·1.5M··4·Mar··2025···big.bin····-ar--····1··4·Mar··2025···ro.txt····d----····-··4·Mar··2025···sub·\n"),
            text);
    }

    [TestMethod]
    public void Render_HeaderAtSeventyFive_PrintsABareHeaderOverTheEmptyThirdColumn()
    {
        string? text = GridDetailsLayout.Render(Windows(WindowsRows(), header: true), 75);

        Assert.AreEqual(
            Spaced(
                $"{Header}·······{Header}······{Header}\n" +
                "-a---····6··4·Mar··2025···a.txt······-ar--····1··4·Mar··2025···ro.txt\n" +
                "-a---·1.5M··4·Mar··2025···big.bin····d----····-··4·Mar··2025···sub·\n"),
            text);
    }

    [TestMethod]
    [DataRow(10UL, "·Name·······\n·a.txt\n·big.bin\n·ro.txt\n·sub·\n")]
    [DataRow(20UL, "·Name········Name······\n·a.txt·······ro.txt\n·big.bin·····sub·\n")]
    [DataRow(25UL, "·Name········Name·······Name\n·a.txt·······ro.txt\n·big.bin·····sub·\n")]
    public void Render_NamesOnlyWithHeader_MatchesEzaAtEachWidth(ulong width, string expected)
    {
        string? text = GridDetailsLayout.Render(NamesOnly(true, "a.txt", "big.bin", "ro.txt", "sub"), width);

        Assert.AreEqual(Spaced(expected), text);
    }

    [TestMethod]
    public void Render_NineNamesWithHeaderAtForty_CountsFourColumnsAndPadsShortNames()
    {
        string? text = GridDetailsLayout.Render(NamesOnly(true, NineNames), 40);

        Assert.AreEqual(Spaced("·Name········Name·····Name·······Name\n·a.txt·······d········g···\n·big.bin·····e········ro.txt\n·c···········f········sub·\n"), text);
    }

    [TestMethod]
    public void Render_NineNamesAtForty_FillsFiveColumns()
    {
        string? text = GridDetailsLayout.Render(NamesOnly(false, NineNames), 40);

        Assert.AreEqual(Spaced("·a.txt·······c·····e·····g··········sub\n·big.bin·····d·····f·····ro.txt\n"), text);
    }

    [TestMethod]
    public void Render_ColouredHeader_PadsOutsideTheEscapes()
    {
        LongListing listing = new([], [Row("a.txt"), Row("big.bin"), Row("ro.txt"), new([], new("\u001b[1;34msub\u001b[0m", 3))], Header: true, UnderlineHeader: true, Windows: true);

        string? text = GridDetailsLayout.Render(listing, 40);

        Assert.AreEqual(
            " \u001b[4mName\u001b[0m        \u001b[4mName\u001b[0m       \u001b[4mName\u001b[0m\n a.txt       ro.txt\n big.bin     \u001b[1;34msub\u001b[0m \n",
            text);
    }

    [TestMethod]
    public void Render_UnixGitColumnWithHeader_MatchesEzaOnLinux()
    {
        LongColumn[] columns = [LongColumn.Permissions, LongColumn.Size, LongColumn.User, LongColumn.Modified, LongColumn.Git];
        LongRow[] rows = [Row(".rw-r--r--", "2", "stewart_rogers", March2025, "-M", "a.txt"), Row(".rw-r--r--", "1", "stewart_rogers", March2025, "-N", "b.txt")];

        string? text = GridDetailsLayout.Render(new LongListing(columns, rows, Header: true, UnderlineHeader: false, Windows: false), 200);

        Assert.AreEqual(
            Spaced(
                "Permissions·Size·User···········Date·Modified·Git··Name·····Permissions·Size·User···········Date·Modified·Git··Name·····\n" +
                ".rw-r--r--·····2·stewart_rogers··4·Mar··2025···-M··a.txt····.rw-r--r--·····1·stewart_rogers··4·Mar··2025···-N··b.txt\n"),
            text);
    }

    [TestMethod]
    public void Render_NoEntries_PrintsNothing()
    {
        Assert.AreEqual(string.Empty, GridDetailsLayout.Render(Windows([], header: true), 80));
    }

    [TestMethod]
    public void Render_NullListing_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GridDetailsLayout.Render(null!, 80));
    }
}
