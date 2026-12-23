namespace Snip.Gdu.Options;

[TestClass]
public sealed class GduCommandLineTests
{
    private static GduCommandLineResult Parse(params string[] arguments) => GduCommandLine.Parse(arguments, new FakeConfigFileSystem());

    private static GduOptions Options(params string[] arguments)
    {
        GduCommandLineResult result = Parse(arguments);
        Assert.IsNull(result.Error);
        return result.Options!;
    }

    private static GduOptions WithoutPaths(GduOptions options) => options with { Paths = [] };

    private static string? Error(params string[] arguments) => Parse(arguments).Error;

    [TestMethod]
    public void Parse_NoArguments_GivesGduDefaults()
    {
        GduOptions options = Options();

        Assert.IsEmpty(options.Paths);
        Assert.AreEqual("/dev/null", options.LogFile);
        CollectionAssert.AreEqual(new[] { "/proc", "/dev", "/sys", "/run" }, options.IgnoreDirs.ToArray());
        Assert.IsTrue(options.WebOpen);
        Assert.AreEqual(Path.Join("home", ".gdu.yaml"), options.ConfigFile);
    }

    [TestMethod]
    [DataRow("--show-apparent-size", "-a")]
    [DataRow("--show-relative-size", "-B")]
    [DataRow("--no-color", "-c")]
    [DataRow("--show-item-count", "-C")]
    [DataRow("--show-disks", "-d")]
    [DataRow("--help", "-h")]
    [DataRow("--no-hidden", "-H")]
    [DataRow("--show-in-kib", "-k")]
    [DataRow("--follow-symlinks", "-L")]
    [DataRow("--show-mtime", "-M")]
    [DataRow("--non-interactive", "-n")]
    [DataRow("--no-progress", "-p")]
    [DataRow("--read-from-storage", "-r")]
    [DataRow("--summarize", "-s")]
    [DataRow("--no-unicode", "-u")]
    [DataRow("--version", "-v")]
    [DataRow("--no-cross", "-x")]
    [DataRow("--show-annexed-size", "-A")]
    public void Parse_BoolFlagLongOrShort_SetsTheSameOption(string longFlag, string shortFlag)
    {
        GduOptions byLong = Options(longFlag);
        GduOptions byShort = Options(shortFlag);
        GduOptions byValue = Options(longFlag + "=false");

        Assert.AreNotEqual(WithoutPaths(Options()), WithoutPaths(byLong));
        Assert.AreEqual(WithoutPaths(byLong), WithoutPaths(byShort));
        Assert.AreEqual(WithoutPaths(Options()), WithoutPaths(byValue));
    }

    [TestMethod]
    [DataRow("--sequential")]
    [DataRow("--self-update")]
    [DataRow("--exclusive-size")]
    [DataRow("--enable-profiling")]
    [DataRow("--archive-browsing")]
    [DataRow("--collapse-path")]
    [DataRow("--show-symlink-target")]
    [DataRow("--interactive")]
    [DataRow("--si")]
    [DataRow("--no-prefix")]
    [DataRow("--reverse-sort")]
    [DataRow("--mouse")]
    [DataRow("--no-delete")]
    [DataRow("--no-view-file")]
    [DataRow("--no-spawn-shell")]
    [DataRow("--no-confirm-quit")]
    [DataRow("--ctrl-c-quits")]
    [DataRow("--write-config")]
    [DataRow("--web")]
    public void Parse_LongOnlyBoolFlag_SetsAnOption(string flag)
    {
        Assert.AreNotEqual(WithoutPaths(Options()), WithoutPaths(Options(flag)));
    }

    [TestMethod]
    public void Parse_EveryBoolFlag_LandsInItsField()
    {
        GduOptions options = Options(
            "-aBcCdhHkLMnprsuvxA", "--sequential", "--self-update", "--exclusive-size", "--enable-profiling", "--archive-browsing",
            "--collapse-path", "--show-symlink-target", "--interactive", "--si", "--no-prefix", "--reverse-sort", "--mouse",
            "--no-delete", "--no-view-file", "--no-spawn-shell", "--no-confirm-quit", "--ctrl-c-quits", "--write-config", "--web",
            "--web-open=false");

        bool[] fields =
        [
            options.ShowApparentSize, options.ShowRelativeSize, options.NoColor, options.ShowItemCount, options.ShowDisks,
            options.Help, options.NoHidden, options.ShowInKib, options.FollowSymlinks, options.ShowMTime, options.NonInteractive,
            options.NoProgress, options.ReadFromStorage, options.Summarize, options.NoUnicode, options.Version, options.NoCross,
            options.ShowAnnexedSize, options.Sequential, options.SelfUpdate, options.ExclusiveSize, options.EnableProfiling,
            options.ArchiveBrowsing, options.CollapsePath, options.ShowSymlinkTarget, options.Interactive, options.Si,
            options.NoPrefix, options.ReverseSort, options.Mouse, options.NoDelete, options.NoViewFile, options.NoSpawnShell,
            options.NoConfirmQuit, options.CtrlCQuits, options.WriteConfig, options.Web, !options.WebOpen,
        ];
        CollectionAssert.DoesNotContain(fields, false);
    }

    [TestMethod]
    public void Parse_EveryValueFlagLong_LandsInItsField()
    {
        GduOptions options = Options(
            "--config-file=c.yaml", "--log-file=l", "--output-file=o", "--output-attrs=name", "--input-file=f", "--max-cores=3",
            "--type=a,b", "--exclude-type=c", "--min-size=5", "--ignore-dirs=/x", "--ignore-dirs-pattern=p", "--ignore-from=X",
            "--ignore-from-gitignore=G", "--db=D", "--top=7", "--depth=2", "--trash-command=t", "--shell=sh", "--since=s",
            "--until=u", "--max-age=1d", "--min-age=2d", "--web-listen=:1");

        Assert.AreEqual(
            "c.yaml l o name f 3 a,b c 5 /x p X G D 7 2 t sh s u 1d 2d :1",
            string.Join(' ', options.ConfigFile, options.LogFile, options.OutputFile, options.OutputAttrs, options.InputFile,
                options.MaxCores, string.Join(',', options.Type), string.Join(',', options.ExcludeType), options.MinSize,
                string.Join(',', options.IgnoreDirs), string.Join(',', options.IgnoreDirsPattern), options.IgnoreFrom,
                options.IgnoreFromGitignore, options.Db, options.Top, options.Depth, options.TrashCommand, options.Shell,
                options.Since, options.Until, options.MaxAge, options.MinAge, options.WebListen));
    }

    [TestMethod]
    public void Parse_EveryValueFlagShort_LandsInItsField()
    {
        GduOptions options = Options("-l", "l", "-oo", "-f=f", "-m3", "-Ta", "-Ec", "-i/x", "-Ip", "-XX", "-GG", "-DD", "-t7");

        Assert.AreEqual(
            "l o f 3 a c /x p X G D 7",
            string.Join(' ', options.LogFile, options.OutputFile, options.InputFile, options.MaxCores, string.Join(',', options.Type),
                string.Join(',', options.ExcludeType), string.Join(',', options.IgnoreDirs), string.Join(',', options.IgnoreDirsPattern),
                options.IgnoreFrom, options.IgnoreFromGitignore, options.Db, options.Top));
    }

    [TestMethod]
    public void Parse_BundledShorthandsEndingInAValueFlag_TakesTheNextArgument()
    {
        GduOptions options = Options("-npt", "5", "dir");

        Assert.IsTrue(options.NonInteractive && options.NoProgress);
        Assert.AreEqual(5L, options.Top);
        CollectionAssert.AreEqual(new[] { "dir" }, options.Paths.ToArray());
    }

    [TestMethod]
    public void Parse_PositionalsAnywhereAndAfterDoubleDash_AreAllPaths()
    {
        GduOptions options = Options("a", "-n", "-", "--", "-p", "--top");

        CollectionAssert.AreEqual(new[] { "a", "-", "-p", "--top" }, options.Paths.ToArray());
        Assert.IsFalse(options.NoProgress);
    }

    [TestMethod]
    public void Parse_ListFlagRepeated_ReplacesTheDefaultThenAppends()
    {
        GduOptions options = Options("-i", "a,b", "--ignore-dirs", "\"c,d\"", "-T", "");

        CollectionAssert.AreEqual(new[] { "a", "b", "c,d" }, options.IgnoreDirs.ToArray());
        Assert.IsEmpty(options.Type);
    }

    [TestMethod]
    public void Parse_EveryListFlagRepeated_AppendsToItsOwnList()
    {
        GduOptions options = Options("-T", "a", "-T", "b", "-E", "c", "-E", "d", "-I", "e", "-I", "f", "-i", "g", "-i", "h");

        Assert.AreEqual("a b|c d|e f|g h", string.Join('|', new[] { options.Type, options.ExcludeType, options.IgnoreDirsPattern, options.IgnoreDirs }.Select(list => string.Join(' ', list))));
    }

    [TestMethod]
    public void Parse_NulShorthand_IsUnknown()
    {
        Assert.AreEqual("unknown shorthand flag: '\0' in -\0", Error("-\0"));
    }

    [TestMethod]
    public void Parse_IntFlagWithGoSyntax_ParsesAsStrconvDoes()
    {
        Assert.AreEqual(16L, Options("--top=0x10").Top);
        Assert.AreEqual(-3L, Options("--min-size", "-3").MinSize);
    }

    [TestMethod]
    [DataRow(new[] { "--bogus" }, "unknown flag: --bogus")]
    [DataRow(new[] { "--bogus=1" }, "unknown flag: --bogus")]
    [DataRow(new[] { "-z" }, "unknown shorthand flag: 'z' in -z")]
    [DataRow(new[] { "-npz" }, "unknown shorthand flag: 'z' in -z")]
    [DataRow(new[] { "-t", "x", "t" }, "invalid argument \"x\" for \"-t, --top\" flag: strconv.ParseInt: parsing \"x\": invalid syntax")]
    [DataRow(new[] { "-t5x" }, "invalid argument \"5x\" for \"-t, --top\" flag: strconv.ParseInt: parsing \"5x\": invalid syntax")]
    [DataRow(new[] { "--top=" }, "invalid argument \"\" for \"-t, --top\" flag: strconv.ParseInt: parsing \"\": invalid syntax")]
    [DataRow(new[] { "--top", "99999999999999999999" }, "invalid argument \"99999999999999999999\" for \"-t, --top\" flag: strconv.ParseInt: parsing \"99999999999999999999\": value out of range")]
    [DataRow(new[] { "--depth=x" }, "invalid argument \"x\" for \"--depth\" flag: strconv.ParseInt: parsing \"x\": invalid syntax")]
    [DataRow(new[] { "-m", "x" }, "invalid argument \"x\" for \"-m, --max-cores\" flag: strconv.ParseInt: parsing \"x\": invalid syntax")]
    [DataRow(new[] { "-n=x" }, "invalid argument \"x\" for \"-n, --non-interactive\" flag: strconv.ParseBool: parsing \"x\": invalid syntax")]
    [DataRow(new[] { "--non-interactive=x" }, "invalid argument \"x\" for \"-n, --non-interactive\" flag: strconv.ParseBool: parsing \"x\": invalid syntax")]
    [DataRow(new[] { "--=x" }, "bad flag syntax: --=x")]
    [DataRow(new[] { "---x" }, "bad flag syntax: ---x")]
    [DataRow(new[] { "-i", "a\"b" }, "invalid argument \"a\\\"b\" for \"-i, --ignore-dirs\" flag: parse error on line 1, column 2: bare \" in non-quoted-field")]
    [DataRow(new[] { "-i", "\"a\"b" }, "invalid argument \"\\\"a\\\"b\" for \"-i, --ignore-dirs\" flag: parse error on line 1, column 3: extraneous or missing \" in quoted-field")]
    [DataRow(new[] { "-np", "t", "--top" }, "flag needs an argument: --top")]
    [DataRow(new[] { "-np", "t", "-t" }, "flag needs an argument: 't' in -t")]
    [DataRow(new[] { "t", "--config-file" }, "flag needs an argument: --config-file")]
    public void Parse_BadCommandLine_GivesGdusMessage(string[] arguments, string expected)
    {
        Assert.AreEqual(expected, Error(arguments));
        Assert.IsNull(Parse(arguments).Options);
    }

    [TestMethod]
    public void Parse_MissingExplicitConfigFile_TellsGdusIgnoringMessageAndCarriesOn()
    {
        GduCommandLineResult result = Parse("--config-file", "nosuch.yaml", "-np", "t");

        Assert.IsNull(result.Error);
        Assert.AreEqual("nosuch.yaml", result.Options!.ConfigFile);
        CollectionAssert.AreEqual(
            new[] { "gdu: ignoring the config file: nosuch.yaml: open nosuch.yaml: The system cannot find the file specified." },
            result.ConfigMessages.ToArray());
    }

    [TestMethod]
    public void Parse_MissingDefaultConfigFile_SaysNothing()
    {
        Assert.IsEmpty(Parse("t").ConfigMessages);
    }

    [TestMethod]
    public void Parse_ConfigFileThenCommandLine_CommandLineOverrides()
    {
        FakeConfigFileSystem files = new();
        files.Files["c.yaml"] = "no-prefix: true\ntop: 3\ntype: [txt]\nignore-dirs:\n- /a\n";

        GduCommandLineResult result = GduCommandLine.Parse(["--config-file=c.yaml", "--no-prefix=false", "-T", "yaml", "-i", "/b"], files);

        Assert.IsFalse(result.Options!.NoPrefix);
        Assert.AreEqual(3L, result.Options.Top);
        CollectionAssert.AreEqual(new[] { "yaml" }, result.Options.Type.ToArray());
        CollectionAssert.AreEqual(new[] { "/b" }, result.Options.IgnoreDirs.ToArray());
        Assert.IsEmpty(result.ConfigMessages);
    }

    [TestMethod]
    public void Parse_NullArguments_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GduCommandLine.Parse(null!, new FakeConfigFileSystem()));
        Assert.ThrowsExactly<ArgumentNullException>(() => GduCommandLine.Parse([], null!));
    }

    [TestMethod]
    [DataRow("top,type", "a|b", false, null, "a", "-t", "5", "-T=x", "-T", "y", "b")]
    [DataRow("summarize", "a|--top", true, null, "--summarize=false", "a", "--", "--top")]
    [DataRow("non-interactive", "", false, "unknown flag: --bogus", "-n", "--bogus", "a")]
    public void ParseSetFlags_CommandLine_NamesTheFlagsSetAndTheArguments(string setFlags, string arguments, bool endedByTerminator, string? error, params string[] words)
    {
        GduParsedFlags flags = GduCommandLine.ParseSetFlags(words);

        Assert.AreEqual(setFlags, string.Join(',', flags.SetFlags.Order(StringComparer.Ordinal)));
        Assert.AreEqual(arguments, string.Join('|', flags.Arguments));
        Assert.AreEqual(endedByTerminator, flags.EndedByTerminator);
        Assert.AreEqual(error, flags.Error);
    }

    [TestMethod]
    public void ParseSetFlags_NullArguments_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => GduCommandLine.ParseSetFlags(null!));
}
