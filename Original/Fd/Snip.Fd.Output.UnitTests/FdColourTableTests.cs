namespace Snip.Fd.Output;

/// <summary>
/// Pins the colours fd 10.5.2 chose for each entry, measured on Windows on 2026-12-16 and, with links, modes and special
/// files, on Linux and Windows on 2026-12-23.
/// </summary>
[TestClass]
public sealed class FdColourTableTests
{
    private const int Mode644 = 0x1A4;
    private const int Mode755 = 0x1ED;
    private const int SetUserId = 0x800;
    private const int SetGroupId = 0x400;
    private const int Sticky = 0x200;
    private const int OtherWrite = 0x2;

    private static string? FileStyle(string? lsColors, string name, int mode = Mode644) =>
        FdColourTable.FromLsColors(lsColors).StyleFor(new ColouredEntry(name) { Mode = mode });

    private static string? KindStyle(string? lsColors, FdFileKind kind) =>
        FdColourTable.FromLsColors(lsColors).StyleFor(new ColouredEntry("a.rs", kind));

    private static string? LinkStyle(string? lsColors, bool leadsSomewhere) =>
        FdColourTable.FromLsColors(lsColors).StyleFor(new ColouredEntry("a.rs", FdFileKind.Link) { LinkLeadsSomewhere = leadsSomewhere });

    private static string? DirectoryStyle(string? lsColors, int mode) =>
        FdColourTable.FromLsColors(lsColors).StyleFor(new ColouredEntry("a.rs", FdFileKind.Directory) { Mode = mode });

    [TestMethod]
    [DataRow("main.rs", "38;5;48")]
    [DataRow("A.RS", "38;5;48")]
    [DataRow("data.json", "38;5;149")]
    [DataRow("a.tar.gz", "4;38;5;203")]
    [DataRow("run.exe", "1;38;5;203")]
    [DataRow("my.TODO", "1")]
    [DataRow("note~", "38;5;243")]
    [DataRow("noext", null)]
    [DataRow("x.xml", null)]
    [DataRow("x.CFUserTextEncoding", null)]
    public void StyleFor_FileInFdsOwnTable_TakesItsSuffixsColour(string name, string? expected)
    {
        Assert.AreEqual(expected, FileStyle(null, name));
    }

    [TestMethod]
    public void FromLsColors_NotSet_IsFdsOwnTable()
    {
        Assert.AreSame(FdColourTable.FdDefault, FdColourTable.FromLsColors(null));
        Assert.AreEqual("38;5;81", FdColourTable.FdDefault.DirectoryStyle);
    }

    [TestMethod]
    [DataRow(null, "38;5;203", "48;5;203;38;5;16")]
    [DataRow("", "1;36", "1;36")]
    [DataRow("or=31:ln=36:mi=35:fi=32", "36", "31")]
    [DataRow("or=31", "1;36", "31")]
    [DataRow("mi=35", "1;36", "1;36")]
    [DataRow("ln=target:fi=31", null, null)]
    [DataRow("ln=target:or=31:no=33", "33", "31")]
    [DataRow("or=39", "1;36", null)]
    [DataRow("ln=0:or=0", null, null)]
    public void StyleFor_Link_TakesLnAndWithoutATargetOr(string? lsColors, string? leading, string? toNothing)
    {
        Assert.AreEqual(leading, LinkStyle(lsColors, leadsSomewhere: true));
        Assert.AreEqual(toNothing, LinkStyle(lsColors, leadsSomewhere: false));
    }

    [TestMethod]
    [DataRow(null, Mode755, "1;38;5;203")]
    [DataRow(null, SetUserId | Mode755, "41;37", DisplayName = "su, which fd's own table leaves out")]
    [DataRow("", SetUserId | SetGroupId, "41;37")]
    [DataRow("", SetGroupId | Mode644, "43;30")]
    [DataRow("", 0x8, "1;32", DisplayName = "group may execute")]
    [DataRow("su=:sg=:ex=:fi=35", SetUserId | SetGroupId | Mode755, "35")]
    [DataRow("su=:ex=31", SetUserId | Mode755, "31")]
    [DataRow("ex=39:fi=35", Mode755, null)]
    public void StyleFor_FileWithModeBits_TakesTheFirstKeyThatHasAStyle(string? lsColors, int mode, string? expected)
    {
        Assert.AreEqual(expected, FileStyle(lsColors, "noext", mode));
    }

    [TestMethod]
    [DataRow("", Sticky | OtherWrite, "42;30")]
    [DataRow("", OtherWrite, "42;34")]
    [DataRow("", Sticky, "44;37")]
    [DataRow("", Mode755, "1;34")]
    [DataRow(null, Sticky | OtherWrite, "42;34", DisplayName = "fd's own table removes tw and, after its newline, not ow")]
    [DataRow(null, Sticky, "38;5;81")]
    [DataRow("tw=0:ow=33", Sticky | OtherWrite, "33")]
    [DataRow("tw=:ow=:st=35", Sticky | OtherWrite, "35")]
    [DataRow("tw=:ow=:st=:di=36", Sticky | OtherWrite, "36")]
    public void StyleFor_DirectoryWithModeBits_TakesTheFirstKeyThatHasAStyle(string? lsColors, int mode, string? expected)
    {
        Assert.AreEqual(expected, DirectoryStyle(lsColors, mode));
    }

    [TestMethod]
    [DataRow(FdFileKind.Pipe, "48;5;81;38;5;16", "33", "34")]
    [DataRow(FdFileKind.Socket, "48;5;203;38;5;16", "1;35", "35")]
    [DataRow(FdFileKind.BlockDevice, "48;5;236;38;5;81", "1;33", "36")]
    [DataRow(FdFileKind.CharacterDevice, "48;5;236;38;5;203", "1;33", "37")]
    public void StyleFor_SpecialFile_TakesItsKindsColourAndNeverASuffixs(FdFileKind kind, string fdsOwn, string builtIn, string given)
    {
        Assert.AreEqual(fdsOwn, KindStyle(null, kind));
        Assert.AreEqual(builtIn, KindStyle(string.Empty, kind));
        Assert.AreEqual(given, KindStyle("pi=34:so=35:bd=36:cd=37:*.rs=31", kind));
        Assert.AreEqual("31", KindStyle("no=31:pi=:so=:bd=:cd=", kind));
    }

    [TestMethod]
    public void StyleFor_EntryOfNoKnownKind_TakesMiThenOrThenNo()
    {
        Assert.AreEqual("35", KindStyle("mi=35:or=31", FdFileKind.Other));
        Assert.AreEqual("31", KindStyle("or=31:no=33", FdFileKind.Other));
        Assert.AreEqual("33", KindStyle("no=33", FdFileKind.Other));
    }

    [TestMethod]
    public void StyleFor_FileWithSeveralHardLinks_TakesMhOnlyWhenItHasAStyle()
    {
        ColouredEntry entry = new("a.rs") { HardLinkCount = 2 };

        Assert.AreEqual("35", FdColourTable.Parse("mh=35:*.rs=31").StyleFor(entry));
        Assert.AreEqual("31", FdColourTable.Parse("*.rs=31").StyleFor(entry));
        Assert.AreEqual("31", FdColourTable.Parse("mh=35:*.rs=31").StyleFor(new ColouredEntry("a.rs")));
    }

    [TestMethod]
    public void StyleFor_KeysWithoutAStyle_AskNothingThatReadsTheDisk()
    {
        FdColourTable colours = FdColourTable.Parse("su=:sg=:ex=:tw=:ow=:st=");
        foreach (FdFileKind kind in Enum.GetValues<FdFileKind>())
        {
            ColouredEntry entry = new("a.rs", kind);

            _ = colours.StyleFor(entry);

            Assert.AreEqual(0, entry.Reads, kind.ToString());
        }
    }

    [TestMethod]
    [DataRow("no=33", "33", "33")]
    [DataRow("no=33:fi=0", null, "33")]
    [DataRow("no=33:fi=39", null, "33")]
    [DataRow("no=33:di=0", "33", "33")]
    [DataRow("no=33:di=39", "33", null)]
    [DataRow("fi=35:di=36", "35", "36")]
    public void StyleFor_KeyWithoutAStyle_TakesNoUnlessFiWasRemoved(string lsColors, string? file, string? directory)
    {
        // Without "di" the built-in 1;34 holds, so it is removed first.
        string value = "di=:" + lsColors;

        Assert.AreEqual(file, FileStyle(value, "noext"));
        Assert.AreEqual(directory, FdColourTable.Parse(value).DirectoryStyle);
        Assert.AreEqual(directory, DirectoryStyle(value, Mode755));
    }

    [TestMethod]
    [DataRow("*.gz=36:*.tar.gz=31", "b.TAR.GZ", "31")]
    [DataRow("*.tar.gz=31:*.gz=36", "a.tar.gz", "36")]
    [DataRow("fi=35:*.rs=xx", "a.rs", "35", DisplayName = "an invalid style leaves fi")]
    [DataRow("fi=35:*.rs=32\n", "a.rs", "35")]
    [DataRow("fi=35:*.rs=39", "a.rs", null, DisplayName = "a style that sets nothing is plain")]
    [DataRow("*x.rs=31:*.rs=xx:fi=35", "x.rs", "35")]
    [DataRow("*=34", "anything", "34")]
    [DataRow("*.RS=31", "x.rs", "31")]
    [DataRow("*.rs=31", ".rs", "31")]
    public void StyleFor_SeveralSuffixes_TakesTheLastThatMatches(string lsColors, string name, string? expected)
    {
        Assert.AreEqual(expected, FileStyle(lsColors, name));
    }

    [TestMethod]
    [DataRow("*.TODO=32:*.todo=33", "my.TODO", "32")]
    [DataRow("*.TODO=32:*.todo=33", "my.Todo", null)]
    [DataRow("*.TODO=32:*.todo=32", "my.Todo", "32", DisplayName = "the same style keeps ignoring case")]
    [DataRow("*.zz=32:*.ZZ=33:*.zz=34", "f.zz", "34")]
    [DataRow("*.rs=31:*.RS=32:*.rs=32", "f.Rs", "32", DisplayName = "only the last style of each counts")]
    [DataRow("*\u00C9.rs=31", "\u00E9.RS", null, DisplayName = "only ASCII letters ignore case")]
    [DataRow("*\u00E9.rs=31", "\u00E9.RS", "31")]
    public void StyleFor_SuffixesDifferingOnlyByCase_AreComparedExactlyWhenTheirStylesDiffer(string lsColors, string name, string? expected)
    {
        Assert.AreEqual(expected, FileStyle(lsColors, name));
    }

    [TestMethod]
    public void StyleFor_NameThatIsNotValidUnicode_IsPlainUnlessItsModeHasAColour()
    {
        FdColourTable colours = FdColourTable.Parse("fi=35:*=34");

        Assert.IsNull(colours.StyleFor(new ColouredEntry(null)));
        Assert.AreEqual("1;32", colours.StyleFor(new ColouredEntry(null) { Mode = Mode755 }));
    }

    [TestMethod]
    [DataRow("::=:=31:di:ln==5:fi=32:")]
    [DataRow("junk:fi=32=44:xx=1:DI=31: di=31:\u001b]0;x:fo\u001b[31m=2")]
    public void Parse_MalformedEntries_AreDroppedAndTheRestHolds(string lsColors)
    {
        Assert.AreEqual("32", FileStyle(lsColors, "a.rs"));
        Assert.AreEqual("1;34", FdColourTable.Parse(lsColors).DirectoryStyle);
    }

    [TestMethod]
    [DataRow("fi=\u001b[31m")]
    [DataRow("fi=31\u001b]0;title\u0007")]
    [DataRow("fi=\\e[31m")]
    public void Parse_StyleHoldingAnEscapeSequence_IsNoStyle(string lsColors)
    {
        Assert.IsNull(FileStyle(lsColors, "a.rs"));
    }

    [TestMethod]
    public void Arguments_Null_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FdColourTable.Parse(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => FdColourTable.FdDefault.StyleFor(null!));
    }
}
