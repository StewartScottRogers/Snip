using System.Runtime.InteropServices;
using Snip.Command.Abstractions;
using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
using Snip.Eza.Options;

namespace Snip.Eza;

/// <summary>
/// <c>snip list</c> end to end over a temporary copy of the fixture eza 0.23.5 was measured on
/// (<c>Documentation/Product/Upstreams/Eza.md</c>). The fixture's root holds a space, so eza quotes it.
/// </summary>
[TestClass]
public sealed class EzaCommandTests
{
    private const string Escape = "\u001b";
    private static readonly char Separator = Path.DirectorySeparatorChar;

    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        EzaCommand command = new();

        Assert.AreEqual("list", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("eza", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/eza-community/eza"), command.Upstream.Repository);
        Assert.IsTrue(command.IsPorted);
    }

    [TestMethod]
    public void AiHelp_ListsTheOptionsAndExitCodes()
    {
        string help = new EzaCommand().AiHelp;

        StringAssert.Contains(help, "## snip list (eza 0.23.5)");
        StringAssert.Contains(help, "`-T`/`--tree`");
        foreach (string option in new[] { "`--total-size`", "`-M`/`--mounts`", "`-@`/`--extended`", "`-X`/`--dereference`", "`--smart-group`", "`--short-nix`" })
        {
            StringAssert.Contains(help, option);
        }

        Assert.IsFalse(help.Contains("Not yet ported", StringComparison.OrdinalIgnoreCase));
        StringAssert.Contains(help, "Git, with `-l`: `--git` adds");
        StringAssert.Contains(help, "`--git-ignore` (what git ignores");
        StringAssert.Contains(help, "`--git-repos-no-status` the branch alone");
        StringAssert.Contains(help, "`--code[=lines|percent|both]` prints a table by language");
        StringAssert.Contains(help, "`-l --loc[=lines|percent|both]` adds");
        StringAssert.Contains(help, "Exit codes: 0 success");
        StringAssert.Contains(help, "3 strict mode");
    }

    [TestMethod]
    public void Run_NullInvocation_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new EzaCommand().Run(null!));
    }

    [TestMethod]
    [DataRow("--help", true)]
    [DataRow("--help", false)]
    [DataRow("-?", true)]
    [DataRow("-?", false)]
    public void Run_Help_PrintsSnipsOwnTextForThePlatform(string option, bool windows)
    {
        using EzaFixture fixture = new() { Windows = windows };

        (int exitCode, string output, string error) = fixture.Run(option);

        Assert.AreEqual(0, exitCode);
        Assert.StartsWith("snip list - show what directories hold, and facts about each entry\n\nUsage: snip list [OPTIONS] [FILE]...\n", output);
        Assert.AreEqual(SnipListHelpText.For(windows), output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_Version_PrintsSnipsLineAndEzasVersion()
    {
        using EzaFixture fixture = new();

        (int exitCode, string output, _) = fixture.Run("-v");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("snip list - a reimplementation of eza's command line, at eza's version\nv0.23.5 [+git]\nhttps://github.com/eza-community/eza\n\n", output);
    }

    [TestMethod]
    public void Run_UnknownOption_ExitsTwoWithEzasError()
    {
        using EzaFixture fixture = new();

        (int exitCode, string output, string error) = fixture.Run("-1", "--bogus");

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.StartsWith("error: unexpected argument '--bogus' found\n\n  tip: a similar argument exists: '--mounts'\n", error);
    }

    [TestMethod]
    public void Run_InvalidSortValue_ExitsTwo()
    {
        using EzaFixture fixture = new();

        (int exitCode, _, string error) = fixture.Run("-1", "-s", "bogus", fixture.Root);

        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(error, "error: invalid value 'bogus' for '--sort <FIELD>'");
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_SortByInodeOnUnix_ListsTheLowestInodeFirst()
    {
        using EzaFixture fixture = new();
        SystemEntryMetadataReader reader = new();
        string[] names = ["a.txt", "big.bin", "empty", "src"];
        string expected = string.Concat(names.OrderBy(name => reader.Read(fixture.PathOf(name)).Inode).Select(name => name + "\n"));

        (int exitCode, string output, string error) = fixture.Run("-1", "-s", "inode", fixture.Root);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_SortByInodeOnWindows_ExitsTwo()
    {
        using EzaFixture fixture = new();

        (int exitCode, _, string error) = fixture.Run("-1", "-s", "inode", fixture.Root);

        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(error, "error: invalid value 'inode' for '--sort <FIELD>'");
    }

    [TestMethod]
    public void Run_StrictModeWithConflictingOptions_ExitsThree()
    {
        using EzaFixture fixture = new();
        fixture.Environment["EZA_STRICT"] = "1";

        (int exitCode, string output, string error) = fixture.Run("-1", "-l", fixture.Root);

        Assert.AreEqual(3, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("eza: strict mode (EZA_STRICT or EXA_STRICT is set) does not take --oneline (-1) beside --long (-l): remove --oneline, or unset the variable\n", error);
    }

    [TestMethod]
    public void Run_TreeWithAllTwice_ExitsThree()
    {
        using EzaFixture fixture = new();

        (int exitCode, _, string error) = fixture.Run("-Taa", fixture.Root);

        Assert.AreEqual(3, exitCode);
        Assert.AreEqual("eza: --tree cannot draw . and .., which --all given twice asks for\n", error);
    }

    [TestMethod]
    public void Run_InvalidColumns_ExitsThree()
    {
        using EzaFixture fixture = new();
        fixture.Environment["COLUMNS"] = "abc";

        (int exitCode, _, string error) = fixture.Run("-1", fixture.Root);

        Assert.AreEqual(3, exitCode);
        Assert.AreEqual("eza: set COLUMNS to the width to list in, a whole number of columns, or unset it; its value \"abc\" was refused: invalid digit found in string\n", error);
    }

    [TestMethod]
    [DataRow("EZA_ICON_SPACING")]
    [DataRow("EXA_ICON_SPACING")]
    public void Run_InvalidIconSpacingWithIcons_ExitsThree(string variable)
    {
        using EzaFixture fixture = new();
        fixture.Environment[variable] = "x";

        (int exitCode, _, string error) = fixture.Run("-1", "--icons=always", fixture.Root);

        Assert.AreEqual(3, exitCode);
        Assert.AreEqual($"eza: set {variable} to the number of spaces to print after an icon, or unset it; its value \"x\" was refused: invalid digit found in string\n", error);
    }

    [TestMethod]
    public void Run_IconsAutoVariableOnAPipe_ReadsTheSpacingAndShowsNoIcons()
    {
        using EzaFixture fixture = new();
        fixture.Environment["EZA_ICONS_AUTO"] = "1";
        fixture.Environment["EZA_ICON_SPACING"] = "x";

        (int exitCode, _, _) = fixture.Run("-1", fixture.Root);

        Assert.AreEqual(3, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-1" }, "a.txt\nbig.bin\nempty\nsrc\n")]
    [DataRow(new string[0], "a.txt\nbig.bin\nempty\nsrc\n")]
    [DataRow(new[] { "-1a" }, ".hidden\na.txt\nbig.bin\nempty\nsrc\n")]
    [DataRow(new[] { "-1A" }, ".hidden\na.txt\nbig.bin\nempty\nsrc\n")]
    [DataRow(new[] { "-1f", "--sort=size", "-r" }, "big.bin\na.txt\n")]
    [DataRow(new[] { "-1", "-r" }, "src\nempty\nbig.bin\na.txt\n")]
    [DataRow(new[] { "-1", "-s", "ext" }, "empty\nsrc\nbig.bin\na.txt\n")]
    [DataRow(new[] { "-1", "--group-directories-first" }, "empty\nsrc\na.txt\nbig.bin\n")]
    [DataRow(new[] { "-1", "--group-directories-last", "-s", "Name" }, "a.txt\nbig.bin\nempty\nsrc\n")]
    [DataRow(new[] { "-1D" }, "empty\nsrc\n")]
    [DataRow(new[] { "-1f" }, "a.txt\nbig.bin\n")]
    [DataRow(new[] { "-1", "-I", "*.txt|*.bin" }, "empty\nsrc\n")]
    [DataRow(new[] { "-w", "20" }, "a.txt    empty\nbig.bin  src\n")]
    [DataRow(new[] { "-x", "-w", "20" }, "a.txt  big.bin\nempty  src\n")]
    [DataRow(new[] { "-1", "--color=never" }, "a.txt\nbig.bin\nempty\nsrc\n")]
    public void Run_ListsADirectoryArgument_AsMeasured(string[] options, string expected)
    {
        using EzaFixture fixture = new();

        (int exitCode, string output, string error) = fixture.Run([.. options, fixture.Root]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_AllTwice_ListsDotAndDotDotFirst()
    {
        using EzaFixture fixture = new();

        (int exitCode, string output, _) = fixture.Run("-1aa", fixture.PathOf("src"));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(".\n..\nmain.rs\nsub\n", output);
    }

    [TestMethod]
    public void Run_AllTwiceReversed_ListsDotAndDotDotLast()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-1aa", "-r", fixture.PathOf("src"));

        Assert.AreEqual("sub\nmain.rs\n..\n.\n", output);
    }

    [TestMethod]
    public void Run_TreatDirsAsFiles_ListsTheDirectoryItselfWithItsParent()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-1", "-d", fixture.PathOf("src"));

        Assert.AreEqual(Quoted(fixture.Root) + Separator + "src\n", output);
    }

    [TestMethod]
    public void Run_FileAndDirectory_ListsTheFileThenTheHeadedDirectory()
    {
        using EzaFixture fixture = new();
        string source = fixture.PathOf("src");

        (int exitCode, string output, _) = fixture.Run("-1", source, fixture.PathOf("a.txt"));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($"{Quoted(fixture.Root)}{Separator}a.txt\n\n{Quoted(source)}:\nmain.rs\nsub\n", output);
    }

    [TestMethod]
    public void Run_TwoDirectories_HeadsEachInCommandLineOrder()
    {
        using EzaFixture fixture = new();
        string empty = fixture.PathOf("empty");
        string source = fixture.PathOf("src");

        (_, string output, _) = fixture.Run("-1", "--no-quotes", source, empty);

        Assert.AreEqual($"{source}:\nmain.rs\nsub\n\n{empty}:\n", output);
    }

    [TestMethod]
    public void Run_FilesGlobbedAway_ListsNothingForThem()
    {
        using EzaFixture fixture = new();

        (int exitCode, string output, _) = fixture.Run("-1", "-I", "a.txt", fixture.PathOf("a.txt"));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
    }

    [TestMethod]
    public void Run_MissingFile_ReportsItListsTheRestAndExitsTwo()
    {
        using EzaFixture fixture = new();
        string missing = fixture.PathOf("nosuch");

        (int exitCode, string output, string error) = fixture.Run("-1", "--no-quotes", missing, fixture.PathOf("src"));

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("main.rs\nsub\n", output);
        Assert.AreEqual($"\"{missing.Replace("\\", "\\\\", StringComparison.Ordinal)}\": {Marshal.GetPInvokeErrorMessage(2)} (os error 2)\n", error);
    }

    [TestMethod]
    public void Run_UnreadableFile_ReportsTheOsError()
    {
        using EzaFixture fixture = new();
        string path = fixture.PathOf("a.txt");
        fixture.FailingReads[path] = new UnauthorizedAccessException();

        (int exitCode, string output, string error) = fixture.Run("-1", path);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        StringAssert.Contains(error, " (os error ");
    }

    [TestMethod]
    public void Run_ReadFailingOtherwise_LetsTheExceptionThrough()
    {
        using EzaFixture fixture = new();
        string path = fixture.PathOf("a.txt");
        fixture.FailingReads[path] = new InvalidOperationException("broken");

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.Run("-1", path));
    }

    [TestMethod]
    public void Run_SymbolicLinkToADirectory_ListsItsContents()
    {
        using EzaFixture fixture = new();
        string source = fixture.PathOf("src");
        fixture.Symlinks.Add(source);

        (_, string output, _) = fixture.Run("-1", source);

        Assert.AreEqual("main.rs\nsub\n", output);
    }

    // Measured: eza lists a junction or directory link whose target is gone as itself, and exits 0.
    [TestMethod]
    [DataRow("-1", "")]
    [DataRow("-l", "l---- 0 ")]
    public void Run_LinkToADirectoryThatIsGone_ListsTheLinkItself(string view, string cells)
    {
        using EzaFixture fixture = new() { Windows = true };
        string link = fixture.PathOf("src", "dead");
        Directory.CreateSymbolicLink(link, "gone");
        fixture.Metadata[link] = new EntryMetadata(EntryKind.Symlink, 0) { WindowsAttributes = FileAttributes.ReparsePoint | FileAttributes.Directory };
        fixture.LinkTexts[link] = "gone";

        (int exitCode, string output, string error) = fixture.Run(view, "--no-time", "--no-quotes", link);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual($"{cells}{fixture.PathOf("src")}\\dead -> gone\n", output); // Windows' separator, wherever the test runs
    }

    [TestMethod]
    public void Run_Tree_DrawsTheBranches()
    {
        using EzaFixture fixture = new();

        (int exitCode, string output, _) = fixture.Run("-T", fixture.PathOf("src"));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($"{Quoted(fixture.Root)}{Separator}src\n├── main.rs\n└── sub\n    └── lib.rs\n", output);
    }

    [TestMethod]
    public void Run_TreeWithLevel_StopsAtTheLevel()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-T", "-L", "1", "--no-quotes", fixture.PathOf("src"));

        Assert.AreEqual($"{fixture.PathOf("src")}\n├── main.rs\n└── sub\n", output);
    }

    [TestMethod]
    public void Run_TreeOfSeveralArguments_SortsThemTogether()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-T", "-r", "-L", "99999999999", "--no-quotes", fixture.PathOf("a.txt"), fixture.PathOf("src"), "--follow-symlinks");

        Assert.AreEqual($"{fixture.PathOf("src")}\n├── sub\n│   └── lib.rs\n└── main.rs\n{fixture.PathOf("a.txt")}\n", output);
    }

    [TestMethod]
    public void Run_TreeInColour_PaintsTheBranchesAndSwitchesToTheName()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-T", "--color=always", fixture.PathOf("src", "sub"));

        Assert.AreEqual(2, output.Split('\n').Length - 1);
        StringAssert.EndsWith(output, $"{Escape}[1;90m└── {Escape}[33mlib.rs{Escape}[0m\n");
    }

    [TestMethod]
    public void Run_TreeWithHyperlinks_ResetsTheBranchStyleBeforeTheLink()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-T", "--color=always", "--hyperlink=always", fixture.PathOf("src", "sub"));

        StringAssert.Contains(output, $"{Escape}[1;90m└── {Escape}[0m{Escape}]8;;file://");
    }

    [TestMethod]
    public void Run_TreeWithIcons_DrawsTheIconAfterTheBranch()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-T", "--icons=always", "--no-quotes", fixture.PathOf("src", "sub"));

        string[] lines = output.Split('\n');
        Assert.EndsWith($"{fixture.PathOf("src", "sub")}", lines[0]);
        Assert.StartsWith("└── ", lines[1]);
        Assert.EndsWith(" lib.rs", lines[1]);
    }

    [TestMethod]
    public void Run_IconsOnAnEmptyDirectory_ShowsAnIcon()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-1", "--icons=always", "-D", fixture.Root);

        Assert.AreEqual(2, output.Split('\n').Length - 1);
        Assert.EndsWith(" src\n", output);
    }

    [TestMethod]
    public void Run_Recurse_ListsEachDirectoryBelowUnderItsHeading()
    {
        using EzaFixture fixture = new();
        string root = fixture.Root;

        (int exitCode, string output, _) = fixture.Run("-1R", "--no-quotes", root);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            $"a.txt\nbig.bin\nempty\nsrc\n\n{root}{Separator}empty:\n\n{root}{Separator}src:\nmain.rs\nsub\n\n{root}{Separator}src{Separator}sub:\nlib.rs\n",
            output);
    }

    [TestMethod]
    public void Run_RecurseWithAllTwice_ListsDotsInEachSection()
    {
        using EzaFixture fixture = new();
        string source = fixture.PathOf("src");

        (_, string output, _) = fixture.Run("-1Raa", "--no-quotes", source);

        Assert.AreEqual($".\n..\nmain.rs\nsub\n\n{source}{Separator}sub:\n.\n..\nlib.rs\n", output);
    }

    [TestMethod]
    public void Run_LongWithoutDatesOrPermissions_PrintsSizesAndNames()
    {
        using EzaFixture fixture = new();

        (int exitCode, string output, _) = fixture.Run("-l", "--no-time", "--no-permissions", "--no-user", fixture.PathOf("a.txt"), fixture.PathOf("big.bin"));

        Assert.AreEqual(0, exitCode);
        string parent = Quoted(fixture.Root) + Separator;
        Assert.AreEqual($"   6 {parent}a.txt\n2.0k {parent}big.bin\n", output);
    }

    [TestMethod]
    [DataRow(true, "-b", "2.0Ki")]
    [DataRow(false, "-b", "2.0Ki")]
    [DataRow(true, "-B", "2,000")]
    [DataRow(false, "-B", "2000")]
    public void Run_LongSizeFormats_PrintTheSizeAsMeasured(bool windows, string option, string size)
    {
        using EzaFixture fixture = new() { Windows = windows };

        (_, string output, _) = fixture.Run("-l", option, "--no-time", "--no-permissions", "--no-user", fixture.PathOf("big.bin"));

        Assert.StartsWith(size + " ", output);
    }

    [TestMethod]
    public void Run_LongWithHeaderAndTimes_PrintsTheDateColumns()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-lh", "-m", "-u", "--time-style=long-iso", "--no-permissions", "--no-user", "--no-quotes", fixture.PathOf("src"));

        Assert.AreEqual(
            "Size Date Modified    Date Accessed    Name\n"
            + "   0 2020-01-02 03:04 2020-01-02 03:04 main.rs\n"
            + "   - 2020-01-02 03:04 2020-01-02 03:04 sub\n",
            output);
    }

    [TestMethod]
    public void Run_LongWithTimeField_PrintsThatDate()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-l", "-t", "mod", "--no-permissions", "--no-user", "--no-filesize", "--no-quotes", "--time-style=+%Y", fixture.PathOf("a.txt"));

        Assert.AreEqual($"2020 {fixture.PathOf("a.txt")}\n", output);
    }

    [TestMethod]
    public void Run_LongTree_DrawsTheBranchesBeforeTheNames()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-lhT", "--no-time", "--no-permissions", "--no-user", "--no-quotes", fixture.PathOf("src", "sub"));

        Assert.AreEqual($"Size Name\n   - {fixture.PathOf("src", "sub")}\n   0 └── lib.rs\n", output);
    }

    [TestMethod]
    public void Run_LongTreeWithoutHeader_DrawsTheBranchesBeforeTheNames()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-lT", "--no-time", "--no-permissions", "--no-user", "-B", "--no-quotes", fixture.PathOf("src", "sub"));

        Assert.AreEqual($"- {fixture.PathOf("src", "sub")}\n0 └── lib.rs\n", output);
    }

    [TestMethod]
    public void Run_LongGridDetails_KeepsTheRenderersLayout()
    {
        using EzaFixture fixture = new();

        (int exitCode, string output, _) = fixture.Run("-lG", "-w", "200", "--no-time", "--no-permissions", "--no-user", fixture.PathOf("a.txt"), fixture.PathOf("big.bin"));

        Assert.AreEqual(0, exitCode);
        StringAssert.Contains(output, "big.bin");
    }

    [TestMethod]
    public void Run_ColourOnAFileWithAParent_PaintsTheParent()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-1", "--color=always", "-d", "--no-quotes", fixture.PathOf("src"));

        Assert.AreEqual($"{Escape}[36m{fixture.Root}{Separator}{Escape}[1;34msrc{Escape}[0m\n", output);
    }

    [TestMethod]
    public void Run_ColourScale_PaintsTheSizes()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-l", "--color=always", "--color-scale=size", "--color-scale-mode=fixed", "--no-time", "--no-permissions", "--no-user", fixture.PathOf("a.txt"));

        Assert.StartsWith($"{Escape}[1;32m6{Escape}[0m ", output);
    }

    [TestMethod]
    public void Run_ColourScaleWithoutFieldsOrColour_PrintsPlainSizes()
    {
        using EzaFixture fixture = new();

        (_, string withColour, _) = fixture.Run("-l", "--color=always", "--no-time", "--no-permissions", "--no-user", fixture.PathOf("a.txt"), "--color-scale");
        (_, string withoutColour, _) = fixture.Run("-l", "--no-time", "--no-permissions", "--no-user", "--no-quotes", fixture.PathOf("a.txt"), "--color-scale");

        StringAssert.Contains(withColour, $"{Escape}[38;2;");
        Assert.AreEqual($"6 {fixture.PathOf("a.txt")}\n", withoutColour);
    }

    [TestMethod]
    public void Run_Absolute_PrintsTheFullPathWhole()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-1", "--no-quotes", fixture.PathOf("a.txt"), "--absolute");

        Assert.AreEqual(fixture.PathOf("a.txt") + "\n", output);
    }

    [TestMethod]
    public void Run_AbsoluteOff_PrintsTheNames()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-1D", "--absolute=off", fixture.Root);

        Assert.AreEqual("empty\nsrc\n", output);
    }

    [TestMethod]
    public void Run_ClassifyAlways_MarksDirectories()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-1D", "-F=always", fixture.Root);

        Assert.AreEqual("empty/\nsrc/\n", output);
    }

    [TestMethod]
    public void Run_NoFileWithStandardInputRedirected_ListsTheNamesReadFromIt()
    {
        using EzaFixture fixture = new();
        string input = fixture.PathOf("src") + "\n\n";

        (int exitCode, string output, _) = fixture.RunWithInput(input, "-1");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("main.rs\nsub\n", output);
    }

    [TestMethod]
    public void Run_StandardInputSeparator_SplitsTheNamesOnIt()
    {
        using EzaFixture fixture = new();
        fixture.Environment["EZA_STDIN_SEPARATOR"] = ";";
        fixture.InputIsTerminal = true;

        (_, string output, _) = fixture.RunWithInput(fixture.PathOf("empty") + ";" + fixture.PathOf("src"), "-1", "--stdin", "--no-quotes");

        Assert.AreEqual($"{fixture.PathOf("empty")}:\n\n{fixture.PathOf("src")}:\nmain.rs\nsub\n", output);
    }

    [TestMethod]
    public void Run_EmptyStandardInput_ListsNothing()
    {
        using EzaFixture fixture = new();

        (int exitCode, string output, string error) = fixture.RunWithInput(string.Empty, "-1");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_FileArgumentsWithStdin_ListTheArgumentsOnly()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.RunWithInput(fixture.PathOf("src"), "-1", "--stdin", "-f", fixture.PathOf("src"));

        Assert.AreEqual("main.rs\n", output);
    }

    [TestMethod]
    public void Run_NoFileOnATerminal_ListsTheCurrentDirectory()
    {
        using EzaFixture fixture = new();
        fixture.InputIsTerminal = true;
        fixture.OutputIsTerminal = true;
        fixture.TerminalWidth = 80;

        (int exitCode, _, string error) = fixture.Run("--color=never", "-d");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
    }

    private static string Quoted(string path) => "'" + path + "'";
}
