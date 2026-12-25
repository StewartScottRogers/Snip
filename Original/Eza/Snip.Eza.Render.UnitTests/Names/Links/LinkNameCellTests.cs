using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Names.Links;

namespace Snip.Eza.Render.UnitTests.Names.Links;

// Every expected text below was measured on eza 0.23.5 (Linux x86_64 under WSL, and Windows x64) with --color=always.
[TestClass]
public sealed class LinkNameCellTests
{
    private const string Esc = "\u001b";
    private const string Reset = Esc + "[0m";
    private const string Fixture = "/home/u/fix";
    private const string Ln = Esc + "[36m";
    private const string Arrow = " " + Esc + "[1;90m->" + Reset + " ";
    private const string BrokenArrow = " " + Esc + "[31m->" + Reset + " ";
    private const string Lp = Esc + "[36m";

    private static readonly EzaTheme Theme = EzaTheme.CreateDefault();
    private static readonly LinkStyles Styles = LinkStyles.FromTheme(Theme);
    private static readonly AnsiStyle LinkStyle = Theme["ln"];

    private static EntryName Link(string name, string? resolved, EntryKind iconKind = EntryKind.File) =>
        new(name, EntryKind.Symlink, Fixture + "/" + name, resolved) { IconKind = iconKind };

    private static NameSettings Settings(bool icons = false, bool classify = false, bool quote = true, bool hyperlink = false, AbsoluteMode absolute = AbsoluteMode.Off) =>
        new(icons, 1, classify, quote, hyperlink, absolute);

    private static GridCell Coloured(EntryName link, LinkTarget target, AnsiStyle targetStyle, NameSettings? settings = null, LinkPathFlavour flavour = LinkPathFlavour.Unix) =>
        LinkNameCell.Render(link, target, settings ?? NameSettings.Default, LinkStyle, targetStyle, Styles, flavour);

    private static GridCell Plain(EntryName link, LinkTarget target, NameSettings? settings = null, LinkPathFlavour flavour = LinkPathFlavour.Unix) =>
        LinkNameCell.Render(link, target, settings ?? NameSettings.Default, AnsiStyle.Plain, AnsiStyle.Plain, LinkStyles.Plain, flavour);

    private static LinkTarget File(string path) => new(path, EntryKind.File, false);

    private static LinkTarget Directory(string path) => new(path, EntryKind.Directory, false);

    private static LinkTarget Broken(string path) => new(path, EntryKind.Symlink, true);

    private static AnsiStyle DirectoryStyle => Theme.FileNameStyle(EntryKind.Directory, false, "sub");

    [TestMethod]
    [DataRow("d\u001bx/f\u0007g", true, "d\\u{1b}x/f\\u{7}g")]
    [DataRow("s p\u0007/y\rz", true, "'s p\\u{7}'/y\\rz")]
    [DataRow("s p\u0007/y\rz", false, "s p\\u{7}/y\\rz")]
    [DataRow("t\u009bt", true, "t\u009bt")]
    public void Render_ControlCharactersInAPlainTarget_AreEscaped(string target, bool quote, string expected)
    {
        GridCell cell = Plain(Link("ln\u001bk", Fixture + "/t"), File(target), Settings(quote: quote));

        Assert.AreEqual("ln\\u{1b}k -> " + expected, cell.Text);
    }

    [TestMethod]
    [DataRow("br\u001b oken/\u0007t", true, "'br\\u{1b} oken/\\u{7}t'")]
    [DataRow("br\u001b oken/\u0007t", false, "br\\u{1b} oken/\\u{7}t")]
    [DataRow("it's\u007f", true, "\"it's\\u{7f}\"")]
    [DataRow("gone\nq", true, "gone\\nq")]
    [DataRow("tab\tq", true, "tab\\tq")]
    [DataRow("go\u009bx", true, "go\u009bx")]
    public void Render_ControlCharactersInABrokenTarget_AreEscaped(string target, bool quote, string expected)
    {
        NameSettings settings = Settings(quote: quote);

        GridCell plain = Plain(Link("l4", null), Broken(target), settings);
        GridCell coloured = Coloured(Link("l4", null), Broken(target), AnsiStyle.Plain, settings);

        Assert.AreEqual("l4 -> " + expected, plain.Text);
        Assert.AreEqual(Ln + "l4" + Reset + BrokenArrow + Esc + "[4;31m" + expected + Reset, coloured.Text);
    }

    [TestMethod]
    public void Render_ControlCharactersInAColouredLinkAndTarget_PaintsTheEscapes()
    {
        const string Red = Esc + "[31m";

        GridCell cell = Coloured(Link("ln\u001bk", Fixture + "/x"), File("s p\u0007/y\rz"), AnsiStyle.Plain);

        Assert.AreEqual(
            Ln + "ln" + Red + "\\u{1b}" + Ln + "k" + Reset + Arrow + Lp + "'s p" + Red + "\\u{7}" + Lp + "'/" + Reset + "y" + Red + "\\r" + Reset + "z",
            cell.Text);
        Assert.AreEqual(28, cell.DisplayWidth);
    }

    [TestMethod]
    public void Render_ControlCharacterInAHyperlinkedLink_IsEscapedInTheLinkAndTheTarget()
    {
        GridCell cell = Plain(Link("ln\u001bk", "/w/s p\u0007"), Directory("s p\u0007"), Settings(hyperlink: true));

        Assert.AreEqual(Esc + "]8;;file:///w/s%20p%07" + Esc + "\\ln\\u{1b}k" + Esc + "]8;;" + Esc + "\\ -> 's p\\u{7}'", cell.Text);
    }

    [TestMethod]
    public void Render_PlainFileTarget_PrintsNameArrowTarget()
    {
        GridCell cell = Plain(Link("link.txt", Fixture + "/a.txt"), File("a.txt"));

        Assert.AreEqual(new GridCell("link.txt -> a.txt", 17), cell);
    }

    [TestMethod]
    public void Render_ColouredPlainFileTarget_LeavesTheTargetBare()
    {
        GridCell cell = Coloured(Link("link.txt", Fixture + "/a.txt"), File("a.txt"), AnsiStyle.Plain);

        Assert.AreEqual(Ln + "link.txt" + Reset + Arrow + "a.txt", cell.Text);
        Assert.AreEqual(17, cell.DisplayWidth);
    }

    [TestMethod]
    public void Render_ColouredTargetInADirectory_PaintsTheDirectoryInLp()
    {
        GridCell cell = Coloured(Link("deep", Fixture + "/sub/in.txt"), File("sub/in.txt"), AnsiStyle.Plain);

        Assert.AreEqual(Ln + "deep" + Reset + Arrow + Lp + "sub/" + Reset + "in.txt", cell.Text);
        Assert.AreEqual(18, cell.DisplayWidth);
    }

    [TestMethod]
    public void Render_WindowsTargetInADirectory_PrintsTheBackslash()
    {
        GridCell cell = Coloured(Link("deep", @"\\?\C:\fix\sub\in.txt"), File(@"sub\in.txt"), AnsiStyle.Plain, flavour: LinkPathFlavour.Windows);

        Assert.AreEqual(Ln + "deep" + Reset + Arrow + Lp + @"sub\" + Reset + "in.txt", cell.Text);
    }

    [TestMethod]
    public void Render_WindowsAbsoluteTargetWithSpace_QuotesTheDirectoryAlone()
    {
        GridCell cell = Coloured(Link("abs", @"\\?\C:\Users\A B\x\a.txt"), File(@"C:\Users\A B\x\a.txt"), AnsiStyle.Plain, flavour: LinkPathFlavour.Windows);

        Assert.AreEqual(Ln + "abs" + Reset + Arrow + Lp + @"'C:\Users\A B\x'\" + Reset + "a.txt", cell.Text);
    }

    [TestMethod]
    public void Render_TargetDirectoryWithSpace_QuotesTheDirectoryThenTheSeparator()
    {
        GridCell cell = Coloured(Link("spdir", Fixture + "/sp dir/f.txt"), File("sp dir/f.txt"), AnsiStyle.Plain);

        Assert.AreEqual(Ln + "spdir" + Reset + Arrow + Lp + "'sp dir'/" + Reset + "f.txt", cell.Text);
    }

    [TestMethod]
    public void Render_TargetNameWithSpace_QuotesTheNameAlone()
    {
        GridCell cell = Coloured(Link("deepsp", Fixture + "/sub/s p.txt"), File("sub/s p.txt"), AnsiStyle.Plain);

        Assert.AreEqual(Ln + "deepsp" + Reset + Arrow + Lp + "sub/" + Reset + "'s p.txt'", cell.Text);
    }

    [TestMethod]
    public void Render_DirectoryTarget_PaintsTheTargetInItsKindsStyle()
    {
        GridCell cell = Coloured(Link("dlink", Fixture + "/sub", EntryKind.Directory), Directory("sub/"), DirectoryStyle);

        Assert.AreEqual(Ln + "dlink" + Reset + Arrow + Esc + "[1;34msub" + Reset, cell.Text);
    }

    [TestMethod]
    public void Render_DirectoryTargetClassified_MarksTheTargetNotTheLink()
    {
        GridCell cell = Coloured(Link("dlink", Fixture + "/sub", EntryKind.Directory), Directory("sub"), DirectoryStyle, Settings(classify: true));

        Assert.AreEqual(Ln + "dlink" + Reset + Arrow + Esc + "[1;34msub" + Reset + "/", cell.Text);
        Assert.AreEqual(13, cell.DisplayWidth);
    }

    [TestMethod]
    public void Render_PlainDirectoryTargetClassified_MarksTheTarget()
    {
        GridCell cell = Plain(Link("sp link", Fixture + "/sub"), Directory("sub/"), Settings(classify: true));

        Assert.AreEqual(new GridCell("'sp link' -> sub/", 17), cell);
    }

    [TestMethod]
    [DataRow(EntryKind.File, true, "1;32", "*")]
    [DataRow(EntryKind.Pipe, false, "33", "|")]
    [DataRow(EntryKind.File, false, "35", "")]
    public void Render_ClassifiedTargets_MarkByTheResolvedKind(EntryKind kind, bool executable, string codes, string mark)
    {
        LinkTarget target = new("run.sh", kind, false) { IsExecutable = executable };
        AnsiStyle style = new(codes.StartsWith("1;", StringComparison.Ordinal) ? AnsiAttributes.Bold : AnsiAttributes.None, codes[^2..]);

        GridCell cell = Coloured(Link("exe", Fixture + "/run.sh"), target, style, Settings(classify: true));

        Assert.AreEqual(Ln + "exe" + Reset + Arrow + Esc + "[" + codes + "mrun.sh" + Reset + mark, cell.Text);
    }

    [TestMethod]
    public void Render_TargetInADirectoryWithItsOwnColour_SwitchesWithoutAReset()
    {
        AnsiStyle characterDevice = Theme.FileNameStyle(EntryKind.CharacterDevice, false, "null");

        GridCell cell = Coloured(Link("devnull", "/dev/null"), new LinkTarget("/dev/null", EntryKind.CharacterDevice, false), characterDevice);

        Assert.AreEqual(Ln + "devnull" + Reset + Arrow + Lp + "/dev/" + Esc + "[1;33mnull" + Reset, cell.Text);
    }

    [TestMethod]
    public void Render_RootTargetClassified_PrintsTheRootThenTheMark()
    {
        GridCell cell = Coloured(Link("root", "/", EntryKind.Directory), Directory("/"), Theme["mp"], Settings(classify: true));

        Assert.AreEqual(Ln + "root" + Reset + Arrow + Esc + "[1;4;34m/" + Reset + "/", cell.Text);
    }

    [TestMethod]
    public void Render_TargetUnderTheRoot_PrintsOneSeparator()
    {
        GridCell cell = Coloured(Link("h1", "/home", EntryKind.Directory), Directory("//home"), DirectoryStyle);

        Assert.AreEqual(Ln + "h1" + Reset + Arrow + Lp + "/" + Esc + "[1;34mhome" + Reset, cell.Text);
    }

    [TestMethod]
    public void Render_WindowsTargetUnderADrive_PrintsTwoSeparators()
    {
        GridCell cell = Coloured(Link("w6", @"\\?\C:\Windows", EntryKind.Directory), Directory(@"C:\Windows"), DirectoryStyle, flavour: LinkPathFlavour.Windows);

        Assert.AreEqual(Ln + "w6" + Reset + Arrow + Lp + @"C:\\" + Esc + "[1;34mWindows" + Reset, cell.Text);
    }

    [TestMethod]
    public void Render_BrokenTarget_PaintsTheArrowAndTargetBroken()
    {
        GridCell cell = Coloured(Link("broken", Fixture + "/nothing"), Broken("nothing"), AnsiStyle.Plain, Settings(classify: true));

        Assert.AreEqual(Ln + "broken" + Reset + BrokenArrow + Esc + "[4;31mnothing" + Reset, cell.Text);
        Assert.AreEqual(17, cell.DisplayWidth);
    }

    [TestMethod]
    [DataRow("sub//nothing", "sub//nothing")]
    [DataRow("./nothing", "./nothing")]
    [DataRow("sp dir/nothing", "'sp dir/nothing'")]
    [DataRow("a b", "'a b'")]
    [DataRow("it's", "\"it's\"")]
    public void Render_BrokenTarget_PrintsItWholeAsStoredQuotedAsOne(string path, string expected)
    {
        GridCell cell = Coloured(Link("b", Fixture + "/b"), Broken(path), AnsiStyle.Plain);

        Assert.AreEqual(Ln + "b" + Reset + BrokenArrow + Esc + "[4;31m" + expected + Reset, cell.Text);
    }

    [TestMethod]
    public void Render_BrokenWindowsVerbatimTarget_KeepsThePrefix()
    {
        GridCell cell = Plain(Link("w8", @"C:\fix\w8"), Broken(@"\\?\C:\nothing\x"), flavour: LinkPathFlavour.Windows);

        Assert.AreEqual(new GridCell(@"w8 -> \\?\C:\nothing\x", 22), cell);
    }

    [TestMethod]
    public void Render_PlainBrokenTarget_PrintsNoEscape()
    {
        GridCell cell = Plain(Link("brokensp", Fixture + "/a b"), Broken("a b"));

        Assert.AreEqual(new GridCell("brokensp -> 'a b'", 17), cell);
    }

    [TestMethod]
    public void Render_NoQuotes_PrintsDirectoryNameAndBrokenTargetBare()
    {
        GridCell directory = Plain(Link("spdir", Fixture + "/sp dir/f.txt"), File("sp dir/f.txt"), Settings(quote: false));
        GridCell broken = Plain(Link("brokensp", Fixture + "/a b"), Broken("a b"), Settings(quote: false));

        Assert.AreEqual("spdir -> sp dir/f.txt", directory.Text);
        Assert.AreEqual("brokensp -> a b", broken.Text);
    }

    [TestMethod]
    public void Render_IconsColoured_PaintsTheLinksIconInItsStyle()
    {
        GridCell cell = Coloured(Link("deep", Fixture + "/sub/in.txt"), File("sub/in.txt"), AnsiStyle.Plain, Settings(icons: true));

        Assert.AreEqual(Ln + "\U000F086F deep" + Reset + Arrow + Lp + "sub/" + Reset + "in.txt", cell.Text);
        Assert.AreEqual(20, cell.DisplayWidth);
    }

    [TestMethod]
    public void Render_IconsClassifiedDirectoryTarget_ShowsTheFolderIconAndMarksTheTarget()
    {
        GridCell cell = Coloured(Link("dlink", Fixture + "/sub", EntryKind.Directory), Directory("sub"), DirectoryStyle, Settings(icons: true, classify: true));

        Assert.AreEqual(Ln + "\uE5FF dlink" + Reset + Arrow + Esc + "[1;34msub" + Reset + "/", cell.Text);
    }

    [TestMethod]
    public void Render_IconsPlainBroken_PrintsTheFileIcon()
    {
        GridCell cell = Plain(Link("broken", Fixture + "/nothing"), Broken("nothing"), Settings(icons: true, classify: true));

        Assert.AreEqual("\U000F086F broken -> nothing", cell.Text);
    }

    [TestMethod]
    public void Render_Hyperlink_LinksTheLinksNameToItsResolvedTarget()
    {
        GridCell cell = Coloured(Link("deep", Fixture + "/sub/in.txt"), File("sub/in.txt"), AnsiStyle.Plain, Settings(hyperlink: true));

        string expected = Esc + "]8;;file://" + Fixture + "/sub/in.txt" + Esc + "\\" + Ln + "deep" + Reset + Esc + "]8;;" + Esc + "\\"
            + Arrow + Lp + "sub/" + Reset + "in.txt";
        Assert.AreEqual(expected, cell.Text);
    }

    [TestMethod]
    public void Render_HyperlinkBroken_LinksTheLinkItselfUnlessItsPathDoesNotResolve()
    {
        GridCell resolved = Coloured(Link("broken", Fixture + "/broken"), Broken("nothing"), AnsiStyle.Plain, Settings(hyperlink: true));
        GridCell unresolved = Coloured(Link("broken", null), Broken("nothing"), AnsiStyle.Plain, Settings(hyperlink: true));

        string target = BrokenArrow + Esc + "[4;31mnothing" + Reset;
        Assert.AreEqual(Esc + "]8;;file://" + Fixture + "/broken" + Esc + "\\" + Ln + "broken" + Reset + Esc + "]8;;" + Esc + "\\" + target, resolved.Text);
        Assert.AreEqual(Ln + "broken" + Reset + target, unresolved.Text);
    }

    [TestMethod]
    public void Render_ShortNix_AbbreviatesAResolvingTargetsHashesOnly()
    {
        const string Hash = "3n4gpgvpwz0h7wcj8m2k5s1b9d6f0a4q";
        NameSettings settings = NameSettings.Default with { ShortNix = true };

        GridCell resolving = Coloured(Link("nix", null), File($"st/{Hash}-e/{Hash}-z"), AnsiStyle.Plain, settings);
        GridCell directory = Coloured(Link("nixd", null), Directory($"/h/a/st/{Hash}-e"), DirectoryStyle, settings);
        GridCell broken = Coloured(Link("nixb", null), Broken($"st/{Hash}-gone"), AnsiStyle.Plain, settings);

        Assert.AreEqual(Ln + "nix" + Reset + Arrow + Lp + "st/3n4gpgvp…-e/" + Esc + "[1;90m3n4gpgvp…" + Reset + "-z", resolving.Text);
        Assert.AreEqual(Ln + "nixd" + Reset + Arrow + Lp + "/h/a/st/" + Esc + "[1;90m3n4gpgvp…" + Esc + "[34m-e" + Reset, directory.Text);
        Assert.AreEqual(Ln + "nixb" + Reset + BrokenArrow + Esc + $"[4;31mst/{Hash}-gone" + Reset, broken.Text);
    }

    [TestMethod]
    public void Render_ParentAndIcon_StandBeforeTheLinksName()
    {
        EntryName link = Link("lb", null) with { Parent = "t/" };

        GridCell cell = Coloured(link, Broken("nope/gone"), AnsiStyle.Plain, Settings(icons: true));

        Assert.AreEqual(Ln + "\U000F086F t/lb" + Reset + BrokenArrow + Esc + "[4;31mnope/gone" + Reset, cell.Text);
        Assert.AreEqual(19, cell.DisplayWidth);
    }

    [TestMethod]
    public void Render_AbsoluteFollow_PrintsTheResolvedPathUnlessThereIsNone()
    {
        GridCell resolving = Plain(Link("deep", Fixture + "/sub/in.txt"), File("sub/in.txt"), Settings(absolute: AbsoluteMode.Follow));
        GridCell broken = Plain(Link("broken", null), Broken("nothing"), Settings(absolute: AbsoluteMode.Follow));

        Assert.AreEqual(Fixture + "/sub/in.txt -> sub/in.txt", resolving.Text);
        Assert.AreEqual("broken -> nothing", broken.Text);
    }

    [TestMethod]
    public void Render_AbsoluteOnBroken_PrintsTheLinksAbsolutePath()
    {
        GridCell cell = Plain(Link("broken", Fixture + "/nothing"), Broken("nothing"), Settings(absolute: AbsoluteMode.On));

        Assert.AreEqual(Fixture + "/broken -> nothing", cell.Text);
    }

    [TestMethod]
    public void Render_ThemeOverrides_FollowLpXxAndOr()
    {
        EzaTheme theme = EzaTheme.CreateDefault();
        theme["lp"] = new AnsiStyle(AnsiAttributes.Bold, "32");
        theme["xx"] = AnsiStyle.Plain;
        theme["or"] = AnsiStyle.Plain;
        LinkStyles styles = LinkStyles.FromTheme(theme);
        AnsiStyle blueFile = new(AnsiAttributes.None, "34");

        GridCell resolving = LinkNameCell.Render(Link("deep", @"C:\fix\sub\in.txt"), File(@"sub\in.txt"), NameSettings.Default, LinkStyle, blueFile, styles, LinkPathFlavour.Windows);
        GridCell broken = LinkNameCell.Render(Link("broken", Fixture + "/nothing"), Broken("nothing"), NameSettings.Default, LinkStyle, blueFile, styles, LinkPathFlavour.Unix);

        Assert.AreEqual(Ln + "deep" + Reset + " -> " + Esc + @"[1;32msub\" + Reset + Esc + "[34min.txt" + Reset, resolving.Text);
        Assert.AreEqual(Ln + "broken" + Reset + " -> " + Esc + "[4mnothing" + Reset, broken.Text);
    }

    [TestMethod]
    public void Render_PlainLpWithColouredTarget_PrintsTheDirectoryBare()
    {
        EzaTheme theme = EzaTheme.CreateDefault();
        theme["lp"] = AnsiStyle.Plain;
        AnsiStyle characterDevice = theme.FileNameStyle(EntryKind.CharacterDevice, false, "null");

        GridCell cell = LinkNameCell.Render(Link("devnull", "/dev/null"), new LinkTarget("/dev/null", EntryKind.CharacterDevice, false), NameSettings.Default, LinkStyle, characterDevice, LinkStyles.FromTheme(theme), LinkPathFlavour.Unix);

        Assert.AreEqual(Ln + "devnull" + Reset + Arrow + "/dev/" + Esc + "[1;33mnull" + Reset, cell.Text);
    }

    [TestMethod]
    public void Render_NullArguments_Throw()
    {
        EntryName link = Link("l", "/l");
        LinkTarget target = File("a");
        NameSettings settings = NameSettings.Default;

        Assert.ThrowsExactly<ArgumentNullException>(() => LinkNameCell.Render(null!, target, settings, LinkStyle, LinkStyle, Styles, LinkPathFlavour.Unix));
        Assert.ThrowsExactly<ArgumentNullException>(() => LinkNameCell.Render(link, null!, settings, LinkStyle, LinkStyle, Styles, LinkPathFlavour.Unix));
        Assert.ThrowsExactly<ArgumentNullException>(() => LinkNameCell.Render(link, target, null!, LinkStyle, LinkStyle, Styles, LinkPathFlavour.Unix));
        Assert.ThrowsExactly<ArgumentNullException>(() => LinkNameCell.Render(link, target, settings, LinkStyle, null!, Styles, LinkPathFlavour.Unix));
        Assert.ThrowsExactly<ArgumentNullException>(() => LinkNameCell.Render(link, target, settings, LinkStyle, LinkStyle, null!, LinkPathFlavour.Unix));
    }
}
