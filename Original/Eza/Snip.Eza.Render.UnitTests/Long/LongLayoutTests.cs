using Snip.Eza.Render.Long;
using static Snip.Eza.Render.UnitTests.Long.LongFixture;

namespace Snip.Eza.Render.UnitTests.Long;

/// <summary>Pins <see cref="LongLayout"/> to the bytes eza 0.23.5 printed for the same entries.</summary>
[TestClass]
public sealed class LongLayoutTests
{
    [TestMethod]
    public void Render_WindowsFixture_PadsColumnsAndLeavesTheNameUnpadded()
    {
        string text = LongLayout.Render(Windows(WindowsRows(), header: false));

        Assert.AreEqual(
            Spaced("-a---····6··4·Mar··2025·a.txt\n-a---·1.5M··4·Mar··2025·big.bin\n-ar--····1··4·Mar··2025·ro.txt\nd----····-··4·Mar··2025·sub\n"),
            text);
    }

    [TestMethod]
    public void Render_WindowsFixtureWithHeader_WidensColumnsToTheirHeaders()
    {
        string text = LongLayout.Render(Windows(WindowsRows(), header: true));

        Assert.AreEqual(
            Spaced("Mode··Size·Date·Modified·Name\n-a---····6··4·Mar··2025··a.txt\n-a---·1.5M··4·Mar··2025··big.bin\n-ar--····1··4·Mar··2025··ro.txt\nd----····-··4·Mar··2025··sub\n"),
            text);
    }

    [TestMethod]
    public void Render_BytesWithHeader_RightAlignsTheSizeHeader()
    {
        LongRow[] rows = [Row("-a---", "6", March2025, "a.txt"), Row("-a---", "1,500,000", March2025, "big.bin")];

        string text = LongLayout.Render(Windows(rows, header: true));

        Assert.AreEqual(Spaced("Mode·······Size·Date·Modified·Name\n-a---·········6··4·Mar··2025··a.txt\n-a---·1,500,000··4·Mar··2025··big.bin\n"), text);
    }

    [TestMethod]
    public void Render_FlagsColumn_IsLeftAlignedAfterTheSize()
    {
        LongColumn[] columns = [LongColumn.Permissions, LongColumn.Size, LongColumn.Flags, LongColumn.Modified];
        LongRow[] rows = [Row("-a---", "6", "archive", March2025, "a.txt"), Row("-ar--", "1", "readonly-archive", March2025, "ro.txt"), Row("d----", "-", "-", March2025, "sub")];

        string text = LongLayout.Render(Windows(rows, header: false, columns));

        Assert.AreEqual(
            Spaced("-a---·6·archive···········4·Mar··2025·a.txt\n-ar--·1·readonly-archive··4·Mar··2025·ro.txt\nd----·-·-·················4·Mar··2025·sub\n"),
            text);
    }

    [TestMethod]
    public void Render_NoPermissions_StartsWithTheSize()
    {
        LongRow[] rows = [Row("6", March2025, "a.txt"), Row("1.5M", March2025, "big.bin")];

        string text = LongLayout.Render(Windows(rows, header: false, [LongColumn.Size, LongColumn.Modified]));

        Assert.AreEqual(Spaced("···6··4·Mar··2025·a.txt\n1.5M··4·Mar··2025·big.bin\n"), text);
    }

    [TestMethod]
    public void Render_EveryColumnSuppressedWithHeader_PrintsOnlyNames()
    {
        string text = LongLayout.Render(NamesOnly(header: true, "a.txt", "big.bin"));

        Assert.AreEqual("Name\na.txt\nbig.bin\n", text);
    }

    [TestMethod]
    public void Render_ThreeDatesWithHeader_PadsEachDateToItsHeader()
    {
        LongColumn[] columns = [LongColumn.Permissions, LongColumn.Size, LongColumn.Modified, LongColumn.Created, LongColumn.Accessed];
        LongRow[] rows = [Row("-a---", "6", March2025, " 8 Jul  2024", "17 Dec 07:08", "a.txt"), Row("d----", "-", March2025, " 8 Jul  2024", "17 Dec 07:07", "sub")];

        string text = LongLayout.Render(Windows(rows, header: true, columns));

        Assert.AreEqual(
            Spaced("Mode··Size·Date·Modified·Date·Created·Date·Accessed·Name\n-a---····6··4·Mar··2025···8·Jul··2024·17·Dec·07:08··a.txt\nd----····-··4·Mar··2025···8·Jul··2024·17·Dec·07:07··sub\n"),
            text);
    }

    [TestMethod]
    public void Render_EveryUnixColumn_MatchesEzaOnLinux()
    {
        LongColumn[] columns =
        [
            LongColumn.Inode, LongColumn.Octal, LongColumn.Permissions, LongColumn.Links, LongColumn.Size, LongColumn.Blocks, LongColumn.User,
            LongColumn.Group, LongColumn.Flags, LongColumn.SecurityContext, LongColumn.Changed, LongColumn.Created, LongColumn.Accessed,
        ];
        LongRow[] rows =
        [
            Row("24", "0644", ".rw-r--r--", "1", "6", "4.1k", "stewart_rogers", "stewart_rogers", "-", "?", "17 Dec 14:17", "17 Dec 14:17", March2025, "a.txt"),
            Row("23", "0755", "drwxr-xr-x", "2", "-", "-", "stewart_rogers", "stewart_rogers", "-", "?", "17 Dec 14:17", "17 Dec 14:17", "17 Dec 14:17", "sub"),
        ];

        string text = LongLayout.Render(new LongListing(columns, rows, Header: true, UnderlineHeader: false, Windows: false));

        Assert.AreEqual(
            Spaced(
                "inode·Octal·Permissions·Links·Size·Blocksize·User···········Group··········Flags·Security·Context·Date·Changed·Date·Created·Date·Accessed·Name\n" +
                "···24·0644··.rw-r--r--······1····6······4.1k·stewart_rogers·stewart_rogers·-·····?················17·Dec·14:17·17·Dec·14:17··4·Mar··2025··a.txt\n" +
                "···23·0755··drwxr-xr-x······2····-·········-·stewart_rogers·stewart_rogers·-·····?················17·Dec·14:17·17·Dec·14:17·17·Dec·14:17··sub\n"),
            text);
    }

    [TestMethod]
    public void Render_GitColumns_RightAlignTheStatusAndLeftAlignTheRepository()
    {
        LongColumn[] columns = [LongColumn.Permissions, LongColumn.Size, LongColumn.User, LongColumn.Modified, LongColumn.Git];
        LongRow[] gitRows = [Row(".rw-r--r--", "2", "stewart_rogers", March2025, "-M", "a.txt")];
        LongColumn[] repoColumns = [LongColumn.Permissions, LongColumn.Size, LongColumn.User, LongColumn.Modified, LongColumn.GitRepo];
        LongRow[] repoRows = [Row("drwxr-xr-x", "-", "stewart_rogers", March2025, "- -", "plain"), Row("drwxr-xr-x", "-", "stewart_rogers", March2025, "+ main", "repo")];

        string git = LongLayout.Render(new LongListing(columns, gitRows, Header: true, UnderlineHeader: false, Windows: false));
        string repos = LongLayout.Render(new LongListing(repoColumns, repoRows, Header: true, UnderlineHeader: false, Windows: false));

        Assert.AreEqual(Spaced("Permissions·Size·User···········Date·Modified·Git·Name\n.rw-r--r--·····2·stewart_rogers··4·Mar··2025···-M·a.txt\n"), git);
        Assert.AreEqual(
            Spaced("Permissions·Size·User···········Date·Modified·Git·Repo·Name\ndrwxr-xr-x·····-·stewart_rogers··4·Mar··2025··-·-······plain\ndrwxr-xr-x·····-·stewart_rogers··4·Mar··2025··+·main···repo\n"),
            repos);
    }

    [TestMethod]
    public void Render_ColouredHeader_UnderlinesEachHeaderAndPadsOutsideTheEscapes()
    {
        LongRow[] rows = [new([new("\u001b[1;90m-\u001b[0ma\u001b[1;90m---\u001b[0m", 5), new("\u001b[32m6\u001b[0m", 1), new("\u001b[34m 4 Mar  2025\u001b[0m", 12)], Plain("a.txt"))];

        string text = LongLayout.Render(new LongListing(WindowsColumns, rows, Header: true, UnderlineHeader: true, Windows: true));

        Assert.AreEqual(
            "\u001b[4mMode\u001b[0m  \u001b[4mSize\u001b[0m \u001b[4mDate Modified\u001b[0m \u001b[4mName\u001b[0m\n" +
            "\u001b[1;90m-\u001b[0ma\u001b[1;90m---\u001b[0m    \u001b[32m6\u001b[0m \u001b[34m 4 Mar  2025\u001b[0m  a.txt\n",
            text);
    }

    [TestMethod]
    public void Render_NoEntries_PrintsNothingNotEvenTheHeader()
    {
        Assert.AreEqual(string.Empty, LongLayout.Render(Windows([], header: true)));
    }

    [TestMethod]
    public void Render_NullListing_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LongLayout.Render(null!));
    }
}
