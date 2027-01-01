using System.Collections.Generic;

namespace Snip.Eza.Options;

[TestClass]
public sealed class EzaOptionsParserTests
{
    private const string Footer = "For more information, try '--help'.\n";
    private const string SortValues = "  [possible values: name, Name, .name, .Name, size, ext, Ext, date, age, changed, accessed, created, type, none]\n";
    private const string UnixSortValues = "  [possible values: name, Name, .name, .Name, size, ext, Ext, date, age, changed, accessed, created, inode, type, none]\n";
    private const string WhenValues = "  [possible values: always, auto, never]\n";

    private static EzaOptionsParseResult Parse(params string[] arguments) =>
        EzaOptionsParser.Parse(arguments, "eza.exe", _ => null, windowsRules: true);

    private static EzaOptionsParseResult ParseUnix(params string[] arguments) =>
        EzaOptionsParser.Parse(arguments, "eza", _ => null, windowsRules: false);

    private static EzaOptions ParseOptions(params string[] arguments)
    {
        EzaOptionsParseResult result = Parse(arguments);
        Assert.IsNull(result.ErrorText);
        Assert.AreEqual(0, result.ExitCode);
        return result.Options!;
    }

    private static void AssertError(string expected, params string[] arguments) =>
        AssertResult(expected, 2, Parse(arguments));

    private static void AssertStrict(string? expectedMessage, params string[] arguments)
    {
        EzaOptionsParseResult result = EzaOptionsParser.Parse(arguments, "eza.exe", name => name == "EZA_STRICT" ? "1" : null, windowsRules: true);
        if (expectedMessage is null)
        {
            Assert.IsNull(result.ErrorText);
            return;
        }

        AssertResult($"eza: strict mode (EZA_STRICT or EXA_STRICT is set) {expectedMessage}, or unset the variable\n", 3, result);
    }

    private static void AssertResult(string expected, int exitCode, EzaOptionsParseResult result)
    {
        Assert.IsNull(result.Options);
        Assert.AreEqual(expected, result.ErrorText);
        Assert.AreEqual(exitCode, result.ExitCode);
    }

    [TestMethod]
    public void Parse_EveryLongSwitch_SetsItsProperty()
    {
        EzaOptions options = ParseOptions(
            "--stdin", "--oneline", "--long", "--grid", "--across", "--recurse", "--follow-symlinks", "--dereference", "--no-quotes",
            "--short-nix", "--all", "--almost-all", "--only-dirs", "--only-files", "--show-symlinks", "--no-symlinks", "--git-ignore",
            "--group-directories-first", "--group-directories-last", "--reverse", "--header", "--inode", "--octal-permissions",
            "--links", "--binary", "--bytes", "--total-size", "--blocksize", "--group", "--smart-group", "--numeric", "--modified",
            "--accessed", "--changed", "--created", "--flags", "--context", "--git", "--git-repos", "--git-repos-no-status",
            "--mounts", "--extended", "--no-permissions", "--no-filesize", "--no-user", "--no-time", "--no-git");

        bool[] switches =
        [
            options.Stdin, options.OneLine, options.Long, options.Grid, options.Across, options.Recurse, options.FollowSymlinks,
            options.Dereference, options.NoQuotes, options.ShortNix, options.AlmostAll, options.OnlyDirs, options.OnlyFiles,
            options.ShowSymlinks, options.NoSymlinks, options.GitIgnore, options.GroupDirectoriesFirst, options.GroupDirectoriesLast,
            options.Reverse, options.Header, options.Inode, options.OctalPermissions, options.Links, options.Binary, options.Bytes,
            options.TotalSize, options.Blocksize, options.Group, options.SmartGroup, options.Numeric, options.Modified,
            options.Accessed, options.Changed, options.Created, options.Flags, options.Context, options.Git, options.GitRepos,
            options.GitReposNoStatus, options.Mounts, options.Extended, options.NoPermissions, options.NoFilesize, options.NoUser,
            options.NoTime, options.NoGit,
        ];
        CollectionAssert.DoesNotContain(switches, false);
        Assert.AreEqual(1, options.All);
        Assert.IsFalse(options.Tree);
        Assert.IsFalse(options.TreatDirsAsFiles);
        Assert.IsFalse(options.Help);
        Assert.IsFalse(options.Version);
    }

    [TestMethod]
    public void Parse_NothingGiven_LeavesEveryValueUnset()
    {
        EzaOptions options = ParseOptions();

        string?[] values =
        [
            options.Code, options.Classify, options.Absolute, options.Color, options.ColorScaleMode, options.Icons, options.Hyperlink,
            options.IgnoreGlob, options.Sort, options.Loc, options.Time, options.TimeStyle,
        ];
        CollectionAssert.AreEqual(new string?[values.Length], values);
        Assert.IsNull(options.Level);
        Assert.IsNull(options.Width);
        Assert.IsNull(options.ColorScale);
        Assert.AreEqual(0, options.All);
        Assert.AreEqual(0, options.Files.Count);
    }

    [TestMethod]
    public void Parse_EqualsValues_SetsEveryValue()
    {
        EzaOptions options = ParseOptions(
            "--level=+3", "--code=percent", "--width=80", "--classify=never", "--absolute=follow", "--colour=always",
            "--color-scale=age,size", "--color-scale-mode=fixed", "--icons=auto", "--hyperlink=always", "--ignore-glob=*.txt|*.bin",
            "--sort=mod", "--loc=both", "--time=cr", "--time-style=+%Y", "--list-dirs");

        Assert.AreEqual(3UL, options.Level);
        Assert.AreEqual("percent", options.Code);
        Assert.AreEqual(80UL, options.Width);
        Assert.AreEqual("never", options.Classify);
        Assert.AreEqual("follow", options.Absolute);
        Assert.AreEqual("always", options.Color);
        CollectionAssert.AreEqual(new[] { "age", "size" }, options.ColorScale!.ToArray());
        Assert.AreEqual("fixed", options.ColorScaleMode);
        Assert.AreEqual("auto", options.Icons);
        Assert.AreEqual("always", options.Hyperlink);
        Assert.AreEqual("*.txt|*.bin", options.IgnoreGlob);
        Assert.AreEqual("mod", options.Sort);
        Assert.AreEqual("both", options.Loc);
        Assert.AreEqual("cr", options.Time);
        Assert.AreEqual("+%Y", options.TimeStyle);
        Assert.IsTrue(options.TreatDirsAsFiles);
    }

    [TestMethod]
    public void Parse_SeparateValues_TakeTheNextArgument()
    {
        EzaOptions options = ParseOptions("-L", "2", "-w", "40", "-s", "size", "-t", "modified", "-I", "", "--time-style", "iso", "--color-scale", "age", "all", "-1");

        Assert.AreEqual(2UL, options.Level);
        Assert.AreEqual(40UL, options.Width);
        Assert.AreEqual("size", options.Sort);
        Assert.AreEqual("modified", options.Time);
        Assert.AreEqual("", options.IgnoreGlob);
        Assert.AreEqual("iso", options.TimeStyle);
        CollectionAssert.AreEqual(new[] { "age", "all" }, options.ColorScale!.ToArray());
        Assert.IsTrue(options.OneLine);
    }

    [TestMethod]
    public void Parse_ShortBundle_CountsAllAndTakesTheRestAsValue()
    {
        EzaOptions options = ParseOptions("-1aa", "-lL2", "-s=name", "-Falways", "-RTGxXAD", "a.txt");

        Assert.AreEqual(2, options.All);
        Assert.AreEqual(2UL, options.Level);
        Assert.AreEqual("name", options.Sort);
        Assert.AreEqual("always", options.Classify);
        Assert.IsTrue(options.OneLine && options.Long && options.Recurse && options.Tree && options.AlmostAll && options.OnlyDirs);
        CollectionAssert.AreEqual(new[] { "a.txt" }, options.Files.ToArray());
    }

    [TestMethod]
    public void Parse_OptionalValueBeforeAnOption_IsGivenWithoutValue()
    {
        EzaOptions options = ParseOptions("-F", "-l", "--color", "--icons", "--", "-x", "--code", "--color-scale");

        Assert.AreEqual("", options.Classify);
        Assert.AreEqual("", options.Color);
        Assert.AreEqual("", options.Icons);
        Assert.IsFalse(options.Across);
        CollectionAssert.AreEqual(new[] { "-x", "--code", "--color-scale" }, options.Files.ToArray());
    }

    [TestMethod]
    public void Parse_EqualsOnlyValueWithoutEquals_LeavesTheNextArgumentAFile()
    {
        EzaOptions options = ParseOptions("--code", "lines", "--absolute", "on", "-", "-l");

        Assert.AreEqual("", options.Code);
        CollectionAssert.AreEqual(new[] { "lines", "-" }, options.Files.ToArray());
        Assert.AreEqual("on", options.Absolute);
    }

    [TestMethod]
    public void Parse_RepeatedValue_LastWins()
    {
        EzaOptions options = ParseOptions("-s", "name", "--sort=size", "--color-scale=age", "--color-scale");

        Assert.AreEqual("size", options.Sort);
        Assert.AreEqual(0, options.ColorScale!.Count);
    }

    [TestMethod]
    [DataRow("-v")]
    [DataRow("--version")]
    [DataRow("-lv")]
    public void Parse_Version_StopsBeforeLaterErrors(string version)
    {
        EzaOptions options = ParseOptions(version, "--bogus", "-R", "-d");

        Assert.IsTrue(options.Version);
    }

    [TestMethod]
    public void Parse_Help_StopsBeforeConflictsAndStrictMode()
    {
        Assert.IsTrue(ParseOptions("-R", "-d", "-?").Help);
        Assert.IsTrue(ParseOptions("--help", "-R", "-d").Help);
        AssertStrict(null, "-?");
    }

    [TestMethod]
    public void Parse_UnknownLongWithSimilar_SuggestsItInTheUsage() =>
        AssertError(
            $"error: unexpected argument '--bogus' found\n\n  tip: a similar argument exists: '--mounts'\n\nUsage: eza.exe --long --mounts [FILE]...\n\n{Footer}",
            "-l", "--bogus", "a.txt");

    [TestMethod]
    public void Parse_UnknownLongAfterUsedOptions_NamesThemInTheOrderLastGiven() =>
        AssertError(
            $"error: unexpected argument '--colr' found\n\n  tip: a similar argument exists: '--color'\n\nUsage: eza.exe --across --all... --level <DEPTH> --color [<WHEN>] <FILE>...\n\n{Footer}",
            "-a", "a.txt", "-x", "-a", "-L", "1", "--colr");

    [TestMethod]
    public void Parse_UnknownLongWhoseSuggestionIsUsed_NamesItOnce() =>
        AssertError(
            $"error: unexpected argument '--colr' found\n\n  tip: a similar argument exists: '--color'\n\nUsage: eza.exe --color [<WHEN>] [FILE]...\n\n{Footer}",
            "--colour", "--colr");

    [TestMethod]
    public void Parse_UnknownLongWithValue_NamesOnlyTheName() =>
        AssertError(
            $"error: unexpected argument '--colorscale' found\n\n  tip: a similar argument exists: '--color-scale'\n\nUsage: eza.exe --color-scale [<FIELDS>...] [FILE]...\n\n{Footer}",
            "--colorscale=x");

    // eza's man page lists these spellings, but the 0.23.5 Windows binary refuses them, and the binary is the oracle.
    [TestMethod]
    [DataRow("--colour-scale", "--color-scale", "--color-scale [<FIELDS>...]")]
    [DataRow("--colour-scale-mode", "--color-scale-mode", "--color-scale-mode <MODE>")]
    public void Parse_ColourScaleSpellingsTheBinaryRefuses_AreUnexpectedAndSuggestColor(string argument, string suggestion, string usage) =>
        AssertError(
            $"error: unexpected argument '{argument}' found\n\n  tip: a similar argument exists: '{suggestion}'\n\nUsage: eza.exe {usage} [FILE]...\n\n{Footer}",
            argument, "a.txt");

    [TestMethod]
    public void Parse_UnknownLongWithNothingSimilar_TipsToPassItAsValue() =>
        AssertError(
            $"error: unexpected argument '--xyzq' found\n\n  tip: to pass '--xyzq' as a value, use '-- --xyzq'\n\nUsage: eza.exe [OPTIONS] [FILE]...\n\n{Footer}",
            "-l", "--xyzq");

    [TestMethod]
    [DataRow("-lz", "-z")]
    [DataRow("-l=", "-=")]
    [DataRow("-5", "-5")]
    public void Parse_UnknownShort_TipsToPassItAsValue(string argument, string shown) =>
        AssertError(
            $"error: unexpected argument '{shown}' found\n\n  tip: to pass '{shown}' as a value, use '-- {shown}'\n\nUsage: eza.exe [OPTIONS] [FILE]...\n\n{Footer}",
            "a.txt", argument);

    [TestMethod]
    public void Parse_ValueRequiredButNextIsUnknownOption_ReportsTheUnknownOption()
    {
        AssertError(
            $"error: unexpected argument '-z' found\n\n  tip: to pass '-z' as a value, use '-- -z'\n\nUsage: eza.exe [OPTIONS] [FILE]...\n\n{Footer}",
            "-L", "-z");
        AssertError(
            $"error: unexpected argument '--bogus' found\n\n  tip: a similar argument exists: '--mounts'\n\nUsage: eza.exe --mounts [FILE]...\n\n{Footer}",
            "-L", "--bogus=1");
    }

    [TestMethod]
    [DataRow("-L", "--long")]
    [DataRow("-L", "-v")]
    [DataRow("-L", "--")]
    [DataRow("-L", "--=x")]
    [DataRow("-lL", null)]
    public void Parse_LevelWithoutValue_IsMissingValue(string first, string? second) =>
        AssertError(
            $"error: a value is required for '--level <DEPTH>' but none was supplied\n\n{Footer}",
            second is null ? [first] : [first, second]);

    [TestMethod]
    [DataRow("--sort")]
    [DataRow("--sort=")]
    [DataRow("-s")]
    public void Parse_SortWithoutValue_IsMissingValueWithPossibleValues(string argument) =>
        AssertError($"error: a value is required for '--sort <FIELD>' but none was supplied\n{SortValues}\n{Footer}", argument);

    [TestMethod]
    public void Parse_EmptyOptionalValues_AreMissingValues()
    {
        AssertError($"error: a value is required for '--color [<WHEN>]' but none was supplied\n{WhenValues}\n{Footer}", "--color=");
        AssertError($"error: a value is required for '--code[=<MODE>]' but none was supplied\n  [possible values: lines, percent, both]\n\n{Footer}", "--code=");
        AssertError($"error: a value is required for '--color-scale [<FIELDS>...]' but none was supplied\n  [possible values: all, age, size]\n\n{Footer}", "--color-scale=");
    }

    [TestMethod]
    public void Parse_InvalidSort_ListsPossibleValues() =>
        AssertError($"error: invalid value 'bad' for '--sort <FIELD>'\n{SortValues}\n{Footer}", "--sort=bad");

    [TestMethod]
    [DataRow("--sort=inode")]
    [DataRow("-sinode")]
    [DataRow("-s=inode")]
    public void Parse_SortByInodeWithUnixRules_IsAccepted(string argument) =>
        Assert.AreEqual("inode", ParseUnix(argument).Options!.Sort);

    [TestMethod]
    public void Parse_SortByInodeWithWindowsRules_IsRefusedAndSuggestsNone() =>
        AssertError($"error: invalid value 'inode' for '--sort <FIELD>'\n{SortValues}\n  tip: a similar value exists: 'none'\n\n{Footer}", "--sort=inode");

    [TestMethod]
    [DataRow("--sort=bogus", "bogus", "")]
    [DataRow("--sort=node", "node", "\n  tip: a similar value exists: 'inode'\n")]
    [DataRow("--sort=INODE", "INODE", "")]
    public void Parse_InvalidSortWithUnixRules_ListsInodeAmongThePossibleValues(string argument, string value, string tip) =>
        AssertResult($"error: invalid value '{value}' for '--sort <FIELD>'\n{UnixSortValues}{tip}\n{Footer}", 2, ParseUnix(argument));

    [TestMethod]
    public void Parse_SortWithoutValueWithUnixRules_ListsInodeAmongThePossibleValues() =>
        AssertResult($"error: a value is required for '--sort <FIELD>' but none was supplied\n{UnixSortValues}\n{Footer}", 2, ParseUnix("--sort="));

    [TestMethod]
    [DataRow("--sort=nme", "nme", "--sort <FIELD>", SortValues, "name")]
    [DataRow("-sSize", "Size", "--sort <FIELD>", SortValues, "size")]
    [DataRow("-t=modd", "modd", "--time <FIELD>", "  [possible values: modified, changed, accessed, created]\n", "modified")]
    [DataRow("-Fl", "l", "--classify [<WHEN>]", WhenValues, "always")]
    public void Parse_InvalidChoiceLikeAValue_SuggestsIt(string argument, string value, string display, string values, string suggestion) =>
        AssertError($"error: invalid value '{value}' for '{display}'\n{values}\n  tip: a similar value exists: '{suggestion}'\n\n{Footer}", argument);

    [TestMethod]
    [DataRow("--color=ALWAYS", "ALWAYS", "--color [<WHEN>]", WhenValues)]
    [DataRow("--icons=yes", "yes", "--icons [<WHEN>]", WhenValues)]
    [DataRow("--hyperlink=x", "x", "--hyperlink [<WHEN>]", WhenValues)]
    [DataRow("--absolute=bad", "bad", "--absolute [<absolute>]", "  [possible values: on, off, follow]\n")]
    [DataRow("--color-scale=age,x", "x", "--color-scale [<FIELDS>...]", "  [possible values: all, age, size]\n")]
    [DataRow("--color-scale-mode=x", "x", "--color-scale-mode <MODE>", "  [possible values: fixed, gradient]\n")]
    [DataRow("--loc=x", "x", "--loc[=<MODE>]", "  [possible values: lines, percent, both]\n")]
    public void Parse_InvalidChoice_ListsPossibleValues(string argument, string value, string display, string values) =>
        AssertError($"error: invalid value '{value}' for '{display}'\n{values}\n{Footer}", argument);

    [TestMethod]
    public void Parse_OptionalValueTakesTheNextFile_AndRefusesIt() =>
        AssertError($"error: invalid value 'a.txt' for '--classify [<WHEN>]'\n{WhenValues}\n{Footer}", "-F", "a.txt");

    [TestMethod]
    [DataRow("-Lx", "x", "--level <DEPTH>", "invalid digit found in string")]
    [DataRow("--level=", "", "--level <DEPTH>", "cannot parse integer from empty string")]
    [DataRow("--width=1e3", "1e3", "--width <COLS>", "invalid digit found in string")]
    [DataRow("--width=+", "+", "--width <COLS>", "invalid digit found in string")]
    [DataRow("--width=-", "-", "--width <COLS>", "invalid digit found in string")]
    [DataRow("--width=18446744073709551616", "18446744073709551616", "--width <COLS>", "number too large to fit in target type")]
    public void Parse_InvalidNumber_GivesRustsReason(string argument, string value, string display, string reason) =>
        AssertError($"error: invalid value '{value}' for '{display}': {reason}\n\n{Footer}", argument);

    [TestMethod]
    public void Parse_LargestNumber_IsRead() =>
        Assert.AreEqual(ulong.MaxValue, ParseOptions("-w", "18446744073709551615").Width);

    [TestMethod]
    [DataRow("bad")]
    [DataRow("")]
    public void Parse_InvalidTimeStyle_SaysWhatToGiveInstead(string value) =>
        AssertError(
            $"error: invalid value '{value}' for '--time-style <STYLE>'\n  [possible values: default, iso, long-iso, full-iso, relative, +<CUSTOM_FORMAT>]\n\nUse one of the names above. For a format of your own, put a + before its date codes: --time-style=+%d/%m/%Y\n\n{Footer}",
            $"--time-style={value}");

    [TestMethod]
    public void Parse_EmptyCustomTimeStyle_AsksForAFormat() =>
        AssertError(
            $"error: invalid value '+' for '--time-style <STYLE>'\n  [possible values: default, iso, long-iso, full-iso, relative, +<CUSTOM_FORMAT>]\n\nNothing follows the +. Use one of the names above, or put date codes after the +: --time-style=+%H:%M\n\n{Footer}",
            "--time-style", "+");

    [TestMethod]
    public void Parse_ValueGivenToASwitch_IsUnexpected()
    {
        AssertError($"error: unexpected value 'x' for '--all...' found; no more were expected\n\nUsage: eza.exe --long --all... [FILE]...\n\n{Footer}", "-l", "--all=x");
        AssertError($"error: unexpected value '' for '--stdin' found; no more were expected\n\nUsage: eza.exe --stdin [FILE]...\n\n{Footer}", "--stdin=");
        AssertError($"error: unexpected value 'x' for '--help' found; no more were expected\n\nUsage: eza.exe --help [FILE]...\n\n{Footer}", "--help=x");
    }

    [TestMethod]
    public void Parse_TwoConflictingOptions_NamesTheFirstGiven()
    {
        AssertError($"error: the argument '--treat-dirs-as-files' cannot be used with '--recurse'\n\nUsage: eza.exe --treat-dirs-as-files [FILE]...\n\n{Footer}", "-d", "-R");
        AssertError($"error: the argument '--recurse' cannot be used with '--treat-dirs-as-files'\n\nUsage: eza.exe --recurse <FILE>...\n\n{Footer}", "-R", "-d", "a.txt");
        AssertError($"error: the argument '--modified' cannot be used with '--time <FIELD>'\n\nUsage: eza.exe --modified --accessed --changed --created [FILE]...\n\n{Footer}", "-m", "-u", "--changed", "-U", "-t", "mod");
        AssertError($"error: the argument '--time <FIELD>' cannot be used with '--accessed'\n\nUsage: eza.exe --time <FIELD> --long [FILE]...\n\n{Footer}", "--time", "mod", "-u", "-l");
    }

    [TestMethod]
    public void Parse_OptionConflictingWithSeveral_ListsThemInOrder() =>
        AssertError(
            $"error: the argument '--treat-dirs-as-files' cannot be used with:\n  --tree\n  --recurse\n\nUsage: eza.exe --treat-dirs-as-files <FILE>...\n\n{Footer}",
            "-d", "-T", "-R", "a.txt");

    [TestMethod]
    public void Parse_InvalidValueBeforeConflict_ReportsTheValue() =>
        AssertError($"error: invalid value 'x' for '--level <DEPTH>': invalid digit found in string\n\n{Footer}", "-R", "-d", "-L", "x");

    [TestMethod]
    [DataRow("lists only with --long (-l): add it", "a.txt")]
    [DataRow("lists only with --long (-l): add it", "--loc", "-1")]
    [DataRow("does not take --across (-x) beside --long (-l): remove --across", "-l", "-1", "-x", "-L", "1")]
    [DataRow("does not take --oneline (-1) beside --long (-l): remove --oneline", "-l", "-L", "1", "-1")]
    [DataRow("takes --level (-L) 1 only when the listing goes into directories: add --recurse (-R) or --tree (-T), remove --level", "-l", "-L", "1")]
    [DataRow(null, "-l", "-L", "1", "-R")]
    [DataRow(null, "-l", "-L", "1", "-T")]
    [DataRow(null, "-l", "-G", "-l", "-l")]
    [DataRow(null, "--code", "-1", "-x")]
    public void Parse_StrictMode_RefusesWhatEzaRefuses(string? message, params string[] arguments) =>
        AssertStrict(message, arguments);

    [TestMethod]
    public void Parse_StrictModeFromExaStrictSetEmpty_Refuses()
    {
        EzaOptionsParseResult result = EzaOptionsParser.Parse(["a.txt"], "eza", name => name == "EXA_STRICT" ? "" : null, windowsRules: false);

        AssertResult("eza: strict mode (EZA_STRICT or EXA_STRICT is set) lists only with --long (-l): add it, or unset the variable\n", 3, result);
    }

    [TestMethod]
    public void Parse_Environment_ReadsEveryVariableWithExaFallbacks()
    {
        Dictionary<string, string> variables = new()
        {
            ["COLUMNS"] = "10",
            ["NO_COLOR"] = "",
            ["LS_COLORS"] = "di=34",
            ["EZA_COLORS"] = "*.txt=31",
            ["EXA_COLORS"] = "ignored",
            ["EXA_ICONS_AUTO"] = "1",
            ["EZA_ICON_SPACING"] = "2",
            ["EXA_GRID_ROWS"] = "3",
            ["EZA_STDIN_SEPARATOR"] = ";",
            ["EXA_MIN_LUMINANCE"] = "50",
            ["EZA_OVERRIDE_GIT"] = "1",
        };

        EzaEnvironment environment = EzaOptionsParser.Parse([], "eza", name => variables.GetValueOrDefault(name), windowsRules: false).Options!.Environment;

        Assert.AreEqual(
            new EzaEnvironment
            {
                Columns = "10",
                NoColor = "",
                LsColors = "di=34",
                EzaColors = "*.txt=31",
                IconsAuto = "1",
                IconSpacing = "2",
                GridRows = "3",
                StdinSeparator = ";",
                MinLuminance = "50",
                OverrideGit = "1",
            },
            environment);
        Assert.IsFalse(environment.Strict);
    }

    [TestMethod]
    public void Parse_NullArguments_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => EzaOptionsParser.Parse(null!, "eza", _ => null, windowsRules: false));
        Assert.ThrowsExactly<ArgumentNullException>(() => EzaOptionsParser.Parse([], null!, _ => null, windowsRules: false));
        Assert.ThrowsExactly<ArgumentNullException>(() => EzaEnvironment.Read(null!));
    }
}
