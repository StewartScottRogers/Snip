using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.UnitTests.Colours.Theme;

[TestClass]
public sealed class EzaThemeTests
{
    private const string Escape = "\u001b";

    // Each prefix was measured from eza 0.23.5 with --color=always (Linux for the Unix cells, Windows for names and sizes).
    [TestMethod]
    [DataRow("di", "[1;34m")]
    [DataRow("ex", "[1;32m")]
    [DataRow("pi", "[33m")]
    [DataRow("so", "[1;31m")]
    [DataRow("bd", "[1;33m")]
    [DataRow("cd", "[1;33m")]
    [DataRow("ln", "[36m")]
    [DataRow("or", "[31m")]
    [DataRow("bO", "[4m")]
    [DataRow("lp", "[36m")]
    [DataRow("mp", "[1;4;34m")]
    [DataRow("cc", "[31m")]
    [DataRow("oc", "[35m")]
    [DataRow("ur", "[1;33m")]
    [DataRow("uw", "[1;31m")]
    [DataRow("ux", "[1;4;32m")]
    [DataRow("ue", "[1;32m")]
    [DataRow("gr", "[33m")]
    [DataRow("gw", "[31m")]
    [DataRow("gx", "[32m")]
    [DataRow("tr", "[33m")]
    [DataRow("tw", "[31m")]
    [DataRow("tx", "[32m")]
    [DataRow("su", "[35m")]
    [DataRow("sf", "[35m")]
    [DataRow("nb", "[32m")]
    [DataRow("nk", "[1;32m")]
    [DataRow("nm", "[33m")]
    [DataRow("ng", "[31m")]
    [DataRow("nt", "[35m")]
    [DataRow("ub", "[32m")]
    [DataRow("uk", "[1;32m")]
    [DataRow("um", "[33m")]
    [DataRow("ug", "[31m")]
    [DataRow("ut", "[35m")]
    [DataRow("df", "[1;32m")]
    [DataRow("ds", "[32m")]
    [DataRow("uu", "[1;33m")]
    [DataRow("gu", "[1;33m")]
    [DataRow("lc", "[1;31m")]
    [DataRow("lm", "[43;31m")]
    [DataRow("xx", "[1;90m")]
    [DataRow("da", "[34m")]
    [DataRow("in", "[35m")]
    [DataRow("hd", "[4m")]
    [DataRow("im", "[35m")]
    [DataRow("vi", "[1;35m")]
    [DataRow("mu", "[36m")]
    [DataRow("lo", "[1;36m")]
    [DataRow("cr", "[1;32m")]
    [DataRow("do", "[32m")]
    [DataRow("co", "[31m")]
    [DataRow("tm", "[2m")]
    [DataRow("cm", "[33m")]
    [DataRow("bu", "[1;4;33m")]
    [DataRow("sc", "[1;33m")]
    public void CreateDefault_Key_HoldsTheMeasuredStyle(string key, string expected)
    {
        EzaTheme theme = EzaTheme.CreateDefault();

        string prefix = theme[key].Prefix;

        Assert.AreEqual(Escape + expected, prefix);
    }

    [TestMethod]
    [DataRow("fi")]
    [DataRow("uR")]
    [DataRow("un")]
    [DataRow("gR")]
    [DataRow("gn")]
    [DataRow("sp")]
    [DataRow("ga")]
    public void CreateDefault_UncolouredOrUnsetKey_IsPlain(string key)
    {
        EzaTheme theme = EzaTheme.CreateDefault();

        bool plain = theme[key].IsPlain;

        Assert.IsTrue(plain);
    }

    [TestMethod]
    public void CreateDefault_Keys_ListsEveryDefaultKey()
    {
        EzaTheme theme = EzaTheme.CreateDefault();

        IReadOnlyCollection<string> keys = theme.Keys;

        Assert.HasCount(61, keys);
        Assert.Contains("uR", keys);
    }

    [TestMethod]
    public void Indexer_Set_ReplacesTheKeysStyleInThisThemeOnly()
    {
        EzaTheme theme = EzaTheme.CreateDefault();

        theme["da"] = AnsiStyle.FromCodes("32");

        Assert.AreEqual($"{Escape}[32m", theme["da"].Prefix);
        Assert.AreEqual($"{Escape}[34m", EzaTheme.CreateDefault()["da"].Prefix);
    }

    [TestMethod]
    public void Indexer_SetNull_Throws()
    {
        EzaTheme theme = EzaTheme.CreateDefault();

        Assert.ThrowsExactly<ArgumentNullException>(() => theme["da"] = null!);
    }

    [TestMethod]
    [DataRow(FileClass.Image, "im")]
    [DataRow(FileClass.Video, "vi")]
    [DataRow(FileClass.Music, "mu")]
    [DataRow(FileClass.Lossless, "lo")]
    [DataRow(FileClass.Crypto, "cr")]
    [DataRow(FileClass.Document, "do")]
    [DataRow(FileClass.Compressed, "co")]
    [DataRow(FileClass.Temp, "tm")]
    [DataRow(FileClass.Compiled, "cm")]
    [DataRow(FileClass.Build, "bu")]
    [DataRow(FileClass.Source, "sc")]
    public void FileClassKey_Class_IsItsEzaColoursKey(FileClass fileClass, string expected)
    {
        string key = EzaTheme.FileClassKey(fileClass);

        Assert.AreEqual(expected, key);
    }

    [TestMethod]
    [DataRow(EntryKind.File, "fi")]
    [DataRow(EntryKind.Directory, "di")]
    [DataRow(EntryKind.Symlink, "ln")]
    [DataRow(EntryKind.Pipe, "pi")]
    [DataRow(EntryKind.Socket, "so")]
    [DataRow(EntryKind.CharacterDevice, "cd")]
    [DataRow(EntryKind.BlockDevice, "bd")]
    public void KindKey_Kind_IsItsEzaColoursKey(EntryKind kind, string expected)
    {
        string key = EzaTheme.KindKey(kind);

        Assert.AreEqual(expected, key);
    }

    [TestMethod]
    [DataRow(EntryKind.Directory, false, "x.png", "[1;34m")]
    [DataRow(EntryKind.Symlink, false, "ln", "[36m")]
    [DataRow(EntryKind.Pipe, false, "pi", "[33m")]
    [DataRow(EntryKind.Socket, false, "X0", "[1;31m")]
    [DataRow(EntryKind.CharacterDevice, false, "null", "[1;33m")]
    [DataRow(EntryKind.BlockDevice, false, "loop0", "[1;33m")]
    [DataRow(EntryKind.File, true, "ye.png", "[1;32m")]
    [DataRow(EntryKind.File, true, "ye.tmp", "[1;32m")]
    [DataRow(EntryKind.File, false, "x.png", "[35m")]
    [DataRow(EntryKind.File, false, "Makefile", "[1;4;33m")]
    [DataRow(EntryKind.File, false, "x.tmp", "[2m")]
    [DataRow(EntryKind.File, false, "a.txt", "")]
    public void FileNameStyle_Entry_GivesTheMeasuredStyle(EntryKind kind, bool isExecutable, string fileName, string expected)
    {
        EzaTheme theme = EzaTheme.CreateDefault();

        string prefix = theme.FileNameStyle(kind, isExecutable, fileName).Prefix;

        Assert.AreEqual(expected.Length == 0 ? string.Empty : Escape + expected, prefix);
    }

    [TestMethod]
    public void FileNameStyle_NullName_Throws()
    {
        EzaTheme theme = EzaTheme.CreateDefault();

        Assert.ThrowsExactly<ArgumentNullException>(() => theme.FileNameStyle(EntryKind.File, false, null!));
    }

    [TestMethod]
    public void Styles_PermissionsOfAnExecutableStickyFile_ReproduceEzasCell()
    {
        // eza 0.23.5 -l --color=always on a regular file with mode 1777 printed this permissions cell.
        EzaTheme theme = EzaTheme.CreateDefault();
        EntryKind kind = EntryKind.File;
        (string Text, AnsiStyle Style)[] spans =
        [
            (".", theme.KindStyle(kind)), ("r", theme["ur"]), ("w", theme["uw"]), ("x", theme.UserExecuteStyle(kind)),
            ("r", theme["gr"]), ("w", theme["gw"]), ("x", theme["gx"]), ("r", theme["tr"]), ("w", theme["tw"]), ("t", theme.SpecialBitStyle(kind)),
        ];

        string cell = Render(spans);

        Assert.AreEqual(
            $".{Escape}[1;33mr{Escape}[31mw{Escape}[4;32mx{Escape}[0m{Escape}[33mr{Escape}[31mw{Escape}[32mx{Escape}[33mr{Escape}[31mw{Escape}[35mt{Escape}[0m",
            cell);
    }

    [TestMethod]
    public void Styles_PermissionsOfAPipe_ReproduceEzasCell()
    {
        // eza 0.23.5 -l --color=always on a named pipe with mode 0644 printed this permissions cell.
        EzaTheme theme = EzaTheme.CreateDefault();
        (string Text, AnsiStyle Style)[] spans =
        [
            ("|", theme.KindStyle(EntryKind.Pipe)), ("r", theme["ur"]), ("w", theme["uw"]), ("-", theme["xx"]),
            ("r", theme["gr"]), ("--", theme["xx"]), ("r", theme["tr"]), ("--", theme["xx"]),
        ];

        string cell = Render(spans);

        Assert.AreEqual($"{Escape}[33m|{Escape}[1mr{Escape}[31mw{Escape}[90m-{Escape}[0m{Escape}[33mr{Escape}[1;90m--{Escape}[0m{Escape}[33mr{Escape}[1;90m--{Escape}[0m", cell);
    }

    [TestMethod]
    [DataRow(EntryKind.File, "[1;4;32m", "[35m")]
    [DataRow(EntryKind.Directory, "[1;32m", "[35m")]
    public void UserExecuteStyleAndSpecialBitStyle_Kind_PickTheFileOrOtherKey(EntryKind kind, string userExecute, string specialBit)
    {
        EzaTheme theme = EzaTheme.CreateDefault();
        theme["sf"] = AnsiStyle.FromCodes("36");

        string execute = theme.UserExecuteStyle(kind).Prefix;
        string special = theme.SpecialBitStyle(kind).Prefix;

        Assert.AreEqual(Escape + userExecute, execute);
        Assert.AreEqual(kind == EntryKind.File ? Escape + specialBit : $"{Escape}[36m", special);
    }

    [TestMethod]
    [DataRow(0, "[32m")]
    [DataRow(1, "[1;32m")]
    [DataRow(2, "[33m")]
    [DataRow(3, "[31m")]
    [DataRow(4, "[35m")]
    [DataRow(5, "[35m")]
    public void SizeNumberStyleAndSizeUnitStyle_Magnitude_GiveTheMeasuredStyle(int magnitude, string expected)
    {
        EzaTheme theme = EzaTheme.CreateDefault();

        string number = theme.SizeNumberStyle(magnitude).Prefix;
        string unit = theme.SizeUnitStyle(magnitude).Prefix;

        Assert.AreEqual(Escape + expected, number);
        Assert.AreEqual(Escape + expected, unit);
    }

    [TestMethod]
    public void SizeNumberStyle_NegativeMagnitude_Throws()
    {
        EzaTheme theme = EzaTheme.CreateDefault();

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => theme.SizeNumberStyle(-1));
    }

    [TestMethod]
    [DataRow(true, false, "uu", "gu")]
    [DataRow(true, true, "uu", "gu")]
    [DataRow(false, true, "uR", "gR")]
    [DataRow(false, false, "un", "gn")]
    public void UserStyleAndGroupStyle_Ownership_PickTheKey(bool isYours, bool isRoot, string userKey, string groupKey)
    {
        EzaTheme theme = EzaTheme.CreateDefault();
        theme["uR"] = AnsiStyle.FromCodes("91");
        theme["un"] = AnsiStyle.FromCodes("92");
        theme["gR"] = AnsiStyle.FromCodes("93");
        theme["gn"] = AnsiStyle.FromCodes("94");

        AnsiStyle user = theme.UserStyle(isYours, isRoot);
        AnsiStyle group = theme.GroupStyle(isYours, isRoot);

        Assert.AreSame(theme[userKey], user);
        Assert.AreSame(theme[groupKey], group);
    }

    [TestMethod]
    [DataRow(EntryKind.File, 3L, "[43;31m")]
    [DataRow(EntryKind.File, 2L, "[43;31m")]
    [DataRow(EntryKind.File, 1L, "[1;31m")]
    [DataRow(EntryKind.Directory, 2L, "[1;31m")]
    public void LinkCountStyle_KindAndCount_GivesTheMeasuredStyle(EntryKind kind, long linkCount, string expected)
    {
        EzaTheme theme = EzaTheme.CreateDefault();

        string prefix = theme.LinkCountStyle(kind, linkCount).Prefix;

        Assert.AreEqual(Escape + expected, prefix);
    }

    private static string Render((string Text, AnsiStyle Style)[] spans)
    {
        string text = string.Empty;
        AnsiStyle previous = AnsiStyle.Plain;
        foreach ((string span, AnsiStyle style) in spans)
        {
            text += AnsiStyle.Infix(previous, style) + span;
            previous = style;
        }

        return text + AnsiStyle.Infix(previous, AnsiStyle.Plain);
    }
}
