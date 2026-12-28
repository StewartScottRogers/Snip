namespace Snip.Bat.Options;

[TestClass]
public sealed class BatOptionsParserTests
{
    private const string Program = "bat.exe";
    private const string MainUsage = "Usage: bat.exe [OPTIONS] [FILE]...\n       bat.exe <COMMAND>\n";
    private const string CacheFooter = "\nFor more information, try '--help'.\n";
    private const string EmptyFile = "error: a value is required for '[FILE]...' but none was supplied\n";

    [TestMethod]
    public void Parse_EveryLongOption_LandsInItsTypedField()
    {
        BatOptions options = ParseOptions(
            "--show-all", "--diff", "--nonprintable-notation", "caret", "--binary=as-text", "--plain", "--fallback-syntax", "rust",
            "--highlight-line", "1", "--highlight-line=2:3", "--file-name", "x.rs", "--diff-context", "+2", "--tabs", "8",
            "--wrap", "never", "--chop-long-lines", "--terminal-width", "-5", "--number-nonblank", "--italic-text", "always",
            "--paging", "always", "--no-paging", "--pager", "less -R", "--map-syntax", "*.x:Rust", "--ignored-suffix", ".dev",
            "--theme", "t", "--theme-light", "l", "--theme-dark", "d", "--list-themes", "--squeeze-blank", "--squeeze-limit", "3",
            "--strip-ansi", "always", "--sanitize", "auto", "--style", "numbers", "--style=+header", "--unbuffered",
            "--completion", "ps1", "--diagnostic", "--quiet-empty", "--acknowledgements", "--set-terminal-title", "--help",
            "--config-dir", "--cache-dir", "--generate-config-file", "--no-config", "--no-custom-assets",
            "--decorations", "never", "--color", "auto", "a.txt", "-", "--", "--bogus");

        Assert.IsTrue(options.ShowAll);
        Assert.AreEqual(BatNonprintableNotation.Caret, options.NonprintableNotation);
        Assert.AreEqual(BatBinaryBehavior.AsText, options.Binary);
        Assert.AreEqual(0, options.PlainCount);
        Assert.IsTrue(options.Diff);
        Assert.AreEqual("rust", options.FallbackSyntax);
        CollectionAssert.AreEqual(new[] { "1", "2:3" }, options.HighlightLines.ToArray());
        CollectionAssert.AreEqual(new[] { "x.rs" }, options.FileNames.ToArray());
        Assert.AreEqual(2UL, options.DiffContext);
        Assert.AreEqual(8UL, options.Tabs);
        Assert.AreEqual(BatWrapMode.Never, options.Wrap);
        Assert.IsTrue(options.ChopLongLines);
        Assert.AreEqual(new BatTerminalWidth(-5, true), options.TerminalWidth);
        Assert.IsTrue(options.NumberNonblank);
        Assert.IsTrue(options.ItalicText);
        Assert.IsNull(options.Paging);
        Assert.IsTrue(options.NoPaging);
        Assert.AreEqual("less -R", options.Pager);
        CollectionAssert.AreEqual(new[] { "*.x:Rust" }, options.MapSyntax.ToArray());
        CollectionAssert.AreEqual(new[] { ".dev" }, options.IgnoredSuffixes.ToArray());
        Assert.AreEqual("t", options.Theme);
        Assert.AreEqual("l", options.ThemeLight);
        Assert.AreEqual("d", options.ThemeDark);
        Assert.IsTrue(options.SqueezeBlank && options.ListThemes);
        Assert.AreEqual(3UL, options.SqueezeLimit);
        Assert.AreEqual(BatWhen.Always, options.StripAnsi);
        Assert.AreEqual(BatWhen.Auto, options.Sanitize);
        CollectionAssert.AreEqual(new[] { "numbers", "+header" }, options.Styles.ToArray());
        Assert.IsTrue(options.Unbuffered);
        Assert.AreEqual(BatCompletionShell.PowerShell, options.Completion);
        Assert.IsTrue(options.Diagnostic && options.QuietEmpty && options.Acknowledgements && options.SetTerminalTitle);
        Assert.IsTrue(options.Help);
        Assert.IsFalse(options.ShortHelp);
        Assert.IsTrue(options.ConfigDir && options.CacheDir && options.GenerateConfigFile);
        Assert.IsTrue(options.NoConfig && options.NoCustomAssets);
        Assert.AreEqual(BatWhen.Never, options.Decorations);
        Assert.AreEqual(BatWhen.Auto, options.Color);
        CollectionAssert.AreEqual(new[] { "a.txt", "-", "--bogus" }, options.Files.ToArray());
    }

    [TestMethod]
    public void Parse_EveryShortOption_LandsInItsTypedField()
    {
        BatOptions options = ParseOptions("-Spl", "rust", "-H1", "-n", "-f", "-P", "-m=*.y:C", "-s", "-r", "1:2", "-r5", "-L", "-u", "-E", "-h", "-V");

        Assert.IsTrue(options.ChopLongLines && options.Number && options.ForceColorization);
        Assert.AreEqual(0, options.PlainCount);
        Assert.AreEqual("rust", options.Language);
        CollectionAssert.AreEqual(new[] { "1" }, options.HighlightLines.ToArray());
        Assert.IsTrue(options.NoPaging);
        CollectionAssert.AreEqual(new[] { "*.y:C" }, options.MapSyntax.ToArray());
        Assert.IsTrue(options.SqueezeBlank && options.ListLanguages && options.Unbuffered && options.QuietEmpty);
        CollectionAssert.AreEqual(new[] { "1:2", "5" }, options.LineRanges.ToArray());
        Assert.IsTrue(options.Help && options.ShortHelp && options.Version);
    }

    [TestMethod]
    public void Parse_OtherPossibleValues_MapToTheirEnumMembers()
    {
        BatOptions options = ParseOptions(
            "--nonprintable-notation", "unicode", "--binary", "no-printing", "--wrap", "auto", "--paging", "never",
            "--italic-text", "never", "--completion", "bash", "--config-file", "--fallback-language", "c");

        Assert.AreEqual(BatNonprintableNotation.Unicode, options.NonprintableNotation);
        Assert.AreEqual(BatBinaryBehavior.NoPrinting, options.Binary);
        Assert.AreEqual(BatWrapMode.Auto, options.Wrap);
        Assert.AreEqual(BatWhen.Never, options.Paging);
        Assert.IsFalse(options.ItalicText);
        Assert.AreEqual(BatCompletionShell.Bash, options.Completion);
        Assert.IsTrue(options.ConfigFile);
        Assert.AreEqual("c", options.FallbackSyntax);
        Assert.AreEqual(BatWrapMode.Character, ParseOptions("--wrap", "character").Wrap);
        Assert.AreEqual(BatWrapMode.Word, ParseOptions("--wrap=word").Wrap);
        Assert.AreEqual(BatCompletionShell.Fish, ParseOptions("--completion", "fish").Completion);
        Assert.AreEqual(BatCompletionShell.Zsh, ParseOptions("--completion", "zsh").Completion);
        Assert.IsTrue(ParseOptions("--no-pager").NoPaging);
    }

    [TestMethod]
    public void Parse_RepeatedOptions_LaterValueWinsAndPlainCounts()
    {
        BatOptions options = ParseOptions("--wrap", "never", "--wrap", "word", "-pp", "-p", "--terminal-width", "+0");

        Assert.AreEqual(BatWrapMode.Word, options.Wrap);
        Assert.AreEqual(3, options.PlainCount);
        Assert.AreEqual(new BatTerminalWidth(0, true), options.TerminalWidth);
    }

    [TestMethod]
    public void Parse_PlainAndNumber_TheLaterOverridesTheEarlier()
    {
        BatOptions plainLast = ParseOptions("-n", "-b", "-p");
        BatOptions numberLast = ParseOptions("-p", "-n");

        Assert.IsFalse(plainLast.Number || plainLast.NumberNonblank);
        Assert.AreEqual(1, plainLast.PlainCount);
        Assert.IsTrue(numberLast.Number);
        Assert.AreEqual(0, numberLast.PlainCount);
    }

    [TestMethod]
    [DataRow("--paging=always -pp", true)]
    [DataRow("-p --paging=always -p", true)]
    [DataRow("-p", true)]
    [DataRow("-pp --paging=always", false)]
    [DataRow("--paging=always", false)]
    public void Parse_PlainAndPaging_TellsWhetherPlainWasLastGivenAfterPaging(string arguments, bool expected)
    {
        Assert.AreEqual(expected, ParseOptions(arguments.Split(' ')).PlainGivenAfterPaging);
    }

    [TestMethod]
    public void Parse_NoPagingAfterPaging_RemovesPaging()
    {
        BatOptions options = ParseOptions("--paging", "always", "-P");

        Assert.IsNull(options.Paging);
        Assert.IsTrue(options.NoPaging);
    }

    [TestMethod]
    [DataRow(new[] { "--bogus", "a.txt" }, "error: unexpected argument '--bogus' found\n\n  tip: to pass '--bogus' as a value, use '-- --bogus'\n\n" + MainUsage)]
    [DataRow(new[] { "-x" }, "error: unexpected argument '-x' found\n\n  tip: to pass '-x' as a value, use '-- -x'\n\n" + MainUsage)]
    [DataRow(new[] { "-n", "a.txt", "-x" }, "error: unexpected argument '-x' found\n\n  tip: to pass '-x' as a value, use '-- -x'\n\n" + MainUsage)]
    [DataRow(new[] { "-nx", "a.txt" }, "error: unexpected argument '-x' found\n\n  tip: to pass '-x' as a value, use '-- -x'\n\n" + MainUsage)]
    [DataRow(new[] { "-A=x" }, "error: unexpected argument '-=' found\n\n  tip: to pass '-=' as a value, use '-- -='\n\n" + MainUsage)]
    [DataRow(new[] { "--tabs", "-1", "a.txt" }, "error: unexpected argument '-1' found\n\n  tip: to pass '-1' as a value, use '-- -1'\n\n" + MainUsage)]
    [DataRow(new[] { "--wrap", "bad", "--bogus" }, "error: unexpected argument '--bogus' found\n\n  tip: to pass '--bogus' as a value, use '-- --bogus'\n\nUsage: bat.exe --wrap <mode> [FILE]...\n")]
    [DataRow(new[] { "-A", "-l", "rust", "--bogus" }, "error: unexpected argument '--bogus' found\n\n  tip: to pass '--bogus' as a value, use '-- --bogus'\n\nUsage: bat.exe --show-all --language <language> [FILE]...\n")]
    [DataRow(new[] { "a.txt", "--bogus" }, "error: unexpected argument '--bogus' found\n\n  tip: to pass '--bogus' as a value, use '-- --bogus'\n\nUsage: bat.exe <FILE>...\n")]
    [DataRow(new[] { "--sty", "numbers", "a.txt" }, "error: unexpected argument '--sty' found\n\n  tip: a similar argument exists: '--style'\n\nUsage: bat.exe --style <components> [FILE]...\n")]
    [DataRow(new[] { "-n", "a.txt", "--sty" }, "error: unexpected argument '--sty' found\n\n  tip: a similar argument exists: '--style'\n\nUsage: bat.exe --number --style <components> <FILE>...\n")]
    [DataRow(new[] { "--style", "plain", "-p", "--sty" }, "error: unexpected argument '--sty' found\n\n  tip: a similar argument exists: '--style'\n\nUsage: bat.exe --style <components> --plain... [FILE]...\n")]
    [DataRow(new[] { "--paging=never", "-P", "--sty" }, "error: unexpected argument '--sty' found\n\n  tip: a similar argument exists: '--style'\n\nUsage: bat.exe --style <components> [FILE]...\n")]
    [DataRow(new[] { "--plai" }, "error: unexpected argument '--plai' found\n\n  tip: a similar argument exists: '--plain'\n\nUsage: bat.exe --plain... [FILE]...\n")]
    [DataRow(new[] { "--fallback-languag", "x" }, "error: unexpected argument '--fallback-languag' found\n\n  tip: a similar argument exists: '--fallback-language'\n\nUsage: bat.exe --fallback-syntax <fallback-syntax> [FILE]...\n")]
    [DataRow(new[] { "--no-conf" }, "error: unexpected argument '--no-conf' found\n\n  tip: to pass '--no-conf' as a value, use '-- --no-conf'\n\n" + MainUsage)]
    [DataRow(new[] { "--lessopen" }, "error: unexpected argument '--lessopen' found\n\n  tip: to pass '--lessopen' as a value, use '-- --lessopen'\n\n" + MainUsage)]
    [DataRow(new[] { "--wrap", "bad", "a.txt" }, "error: invalid value 'bad' for '--wrap <mode>'\n  [possible values: auto, never, character, word]\n")]
    [DataRow(new[] { "--wrap=bad" }, "error: invalid value 'bad' for '--wrap <mode>'\n  [possible values: auto, never, character, word]\n")]
    [DataRow(new[] { "--color", "bad" }, "error: invalid value 'bad' for '--color <when>'\n  [possible values: auto, never, always]\n")]
    [DataRow(new[] { "--strip-ansi", "bad" }, "error: invalid value 'bad' for '--strip-ansi <when>'\n  [possible values: auto, always, never]\n")]
    [DataRow(new[] { "--completion", "x" }, "error: invalid value 'x' for '--completion <SHELL>'\n  [possible values: bash, fish, ps1, zsh]\n")]
    [DataRow(new[] { "--style", "bad", "a.txt" }, "error: invalid value 'bad' for '--style <components>': Unknown style 'bad'\n")]
    [DataRow(new[] { "--style", "numbers, header" }, "error: invalid value 'numbers, header' for '--style <components>': Unknown style ' header'\n")]
    [DataRow(new[] { "--style=++numbers" }, "error: invalid value '++numbers' for '--style <components>': Unknown style '+numbers'\n")]
    [DataRow(new[] { "--style", "" }, "error: invalid value '' for '--style <components>': Unknown style ''\n")]
    [DataRow(new[] { "--tabs", "x" }, "error: invalid value 'x' for '--tabs <T>': must be a number\n")]
    [DataRow(new[] { "--tabs=-1" }, "error: invalid value '-1' for '--tabs <T>': must be a number\n")]
    [DataRow(new[] { "--diff-context", "x" }, "error: invalid value 'x' for '--diff-context <N>': must be a number\n")]
    [DataRow(new[] { "--squeeze-limit", "x" }, "error: invalid value 'x' for '--squeeze-limit <squeeze-limit>': Requires a non-negative number\n")]
    [DataRow(new[] { "--terminal-width", "x" }, "error: invalid value 'x' for '--terminal-width <width>': must be an offset or number\n")]
    [DataRow(new[] { "--terminal-width=99999999999" }, "error: invalid value '99999999999' for '--terminal-width <width>': must be an offset or number\n")]
    [DataRow(new[] { "--terminal-width", "0" }, "error: invalid value '0' for '--terminal-width <width>': terminal width cannot be zero\n")]
    [DataRow(new[] { "--wrap=" }, "error: a value is required for '--wrap <mode>' but none was supplied\n  [possible values: auto, never, character, word]\n")]
    [DataRow(new[] { "--file-name=", "--bogus" }, "error: a value is required for '--file-name <name>' but none was supplied\n")]
    [DataRow(new[] { "", "a.txt" }, EmptyFile)]
    [DataRow(new[] { "--", "" }, EmptyFile)]
    [DataRow(new[] { "", "--version" }, EmptyFile)]
    [DataRow(new[] { "", "a.txt", "--wrap=bad" }, EmptyFile)]
    [DataRow(new[] { "--wrap", "bad", "" }, "error: invalid value 'bad' for '--wrap <mode>'\n  [possible values: auto, never, character, word]\n")]
    [DataRow(new[] { "--wrap" }, "error: a value is required for '--wrap <mode>' but none was supplied\n  [possible values: auto, never, character, word]\n")]
    [DataRow(new[] { "-l" }, "error: a value is required for '--language <language>' but none was supplied\n")]
    [DataRow(new[] { "-lrust", "-nl" }, "error: a value is required for '--language <language>' but none was supplied\n")]
    [DataRow(new[] { "--tabs", "--number", "--bogus" }, "error: a value is required for '--tabs <T>' but none was supplied\n")]
    [DataRow(new[] { "--tabs", "--" }, "error: a value is required for '--tabs <T>' but none was supplied\n")]
    [DataRow(new[] { "--number=x" }, "error: unexpected value 'x' for '--number' found; no more were expected\n\nUsage: bat.exe --number [FILE]...\n")]
    [DataRow(new[] { "-A", "-l", "rust", "--number=x", "a.txt" }, "error: unexpected value 'x' for '--number' found; no more were expected\n\nUsage: bat.exe --show-all --number [FILE]...\n")]
    [DataRow(new[] { "--tabs", "4", "--wrap", "word", "--show-all=x" }, "error: unexpected value 'x' for '--show-all' found; no more were expected\n\nUsage: bat.exe --tabs <T> --show-all [FILE]...\n")]
    [DataRow(new[] { "-l", "rust", "a.txt", "--show-all=x" }, "error: unexpected value 'x' for '--show-all' found; no more were expected\n\nUsage: bat.exe --language <language> --show-all [FILE]...\n")]
    [DataRow(new[] { "--plain=x" }, "error: unexpected value 'x' for '--plain...' found; no more were expected\n\nUsage: bat.exe --plain... [FILE]...\n")]
    [DataRow(new[] { "-A", "--no-paging=x" }, "error: unexpected value 'x' for '--no-paging' found; no more were expected\n\nUsage: bat.exe --show-all --no-paging [FILE]...\n")]
    [DataRow(new[] { "-n", "-L", "-L" }, "error: the argument '--list-languages' cannot be used multiple times\n\n" + MainUsage)]
    [DataRow(new[] { "--completion", "bash", "--completion", "bash" }, "error: the argument '--completion <SHELL>' cannot be used multiple times\n\n" + MainUsage)]
    [DataRow(new[] { "-A", "-l", "rust", "a.txt" }, "error: the argument '--show-all' cannot be used with '--language <language>'\n\nUsage: bat.exe --show-all <FILE>...\n")]
    [DataRow(new[] { "-n", "-d", "-A", "-r", "1", "a.txt" }, "error: the argument '--diff' cannot be used with '--line-range <N:M>'\n\nUsage: bat.exe --number --diff --show-all <FILE>...\n")]
    [DataRow(new[] { "-r", "1", "-d" }, "error: the argument '--line-range <N:M>' cannot be used with '--diff'\n\nUsage: bat.exe --line-range <N:M> [FILE]...\n")]
    [DataRow(new[] { "-f", "--color", "never", "--decorations", "never", "a.txt" }, "error: the argument '--force-colorization' cannot be used with:\n  --color <when>\n  --decorations <when>\n\nUsage: bat.exe --force-colorization <FILE>...\n")]
    [DataRow(new[] { "--color", "never", "--decorations", "never", "-f" }, "error: the argument '--color <when>' cannot be used with '--force-colorization'\n\nUsage: bat.exe --color <when> --decorations <when> [FILE]...\n")]
    [DataRow(new[] { "--config-file", "--list-themes" }, "error: the argument '--config-file' cannot be used with '--list-themes'\n\n" + MainUsage)]
    [DataRow(new[] { "--config-file", "-L", "a.txt" }, "error: the argument '--config-file' cannot be used with '--list-languages'\n\nUsage: bat.exe <FILE>...\n")]
    public void Parse_CommandLineError_WritesClapsBytesAndExitsTwo(string[] arguments, string expected)
    {
        BatOptionsParseResult result = Parse(arguments);

        Assert.AreEqual(expected, result.ErrorMessage);
        Assert.AreEqual(2, result.ExitCode);
        Assert.IsNull(result.Options);
    }

    [TestMethod]
    [DataRow("--version --bogus")]
    [DataRow("-V --bogus")]
    [DataRow("-V -Q")]
    [DataRow("-VQ")]
    [DataRow("-nVQ")]
    [DataRow("-V=x")]
    [DataRow("--version --tab-width=x")]
    [DataRow("--version --wrap=x")]
    [DataRow("--version --style=bogus")]
    [DataRow("--version --plain=x")]
    [DataRow("--version --tabs")]
    [DataRow("--version -r")]
    [DataRow("--version --version")]
    [DataRow("--version cache --bogus")]
    [DataRow("a.txt --version --bogus")]
    [DataRow("--tabs 2 --version --bogus")]
    [DataRow("--diff --line-range 1:2 --version")]
    [DataRow("--list-themes --list-languages --version")]
    public void Parse_Version_WinsOverLaterErrorsAndConflicts(string arguments)
    {
        Assert.IsTrue(ParseOptions(arguments.Split(' ')).Version);
    }

    [TestMethod]
    [DataRow("--bogus --version", "error: unexpected argument '--bogus' found\n\n  tip: to pass '--bogus' as a value, use '-- --bogus'\n\n" + MainUsage)]
    [DataRow("--tabs=x --version", "error: invalid value 'x' for '--tabs <T>': must be a number\n")]
    [DataRow("--tabs x --version", "error: invalid value 'x' for '--tabs <T>': must be a number\n")]
    [DataRow("--tabs --version", "error: a value is required for '--tabs <T>' but none was supplied\n")]
    [DataRow("--version=x --bogus", "error: unexpected value 'x' for '--version' found; no more were expected\n\nUsage: bat.exe --version [FILE]...\n")]
    [DataRow("-L -L --version", "error: the argument '--list-languages' cannot be used multiple times\n\n" + MainUsage)]
    [DataRow("--help --bogus", "error: unexpected argument '--bogus' found\n\n  tip: to pass '--bogus' as a value, use '-- --bogus'\n\nUsage: bat.exe --help [FILE]...\n")]
    [DataRow("cache --version", "error: unexpected argument '--version' found\n\nUsage: bat.exe cache [OPTIONS]\n" + CacheFooter)]
    public void Parse_ErrorBeforeVersion_IsReported(string arguments, string expected)
    {
        BatOptionsParseResult result = Parse(arguments.Split(' '));

        Assert.AreEqual(expected, result.ErrorMessage);
        Assert.AreEqual(2, result.ExitCode);
    }

    [TestMethod]
    [DataRow("BAT_OPTS", "--bogus")]
    [DataRow("BAT_OPTS", "\"unclosed")]
    [DataRow("BAT_TABS", "x")]
    [DataRow("BAT_STYLE", "bogus")]
    public void Parse_VersionOnTheCommandLine_WinsOverABadVariable(string variable, string value)
    {
        BatOptionsParseResult result = Parse(["--version"], new Dictionary<string, string> { [variable] = value }, null);

        Assert.IsNull(result.ErrorMessage);
        Assert.IsTrue(result.Options!.Version);
    }

    [TestMethod]
    [DataRow("--bogus")]
    [DataRow("--theme=\"abc")]
    public void Parse_VersionOnTheCommandLine_WinsOverABadConfigFile(string configFile)
    {
        BatOptionsParseResult result = Parse(["--version"], [], configFile);

        Assert.IsNull(result.ErrorMessage);
        Assert.IsTrue(result.Options!.Version);
    }

    [TestMethod]
    public void Parse_VersionInBatOptsOrConfigFile_WinsOverLaterErrorsButNotOverTheCommandLinesOwn()
    {
        Dictionary<string, string> versionInBatOpts = new() { ["BAT_OPTS"] = "--version --bogus", ["BAT_TABS"] = "x" };

        BatOptionsParseResult fromBatOpts = Parse(["a.txt"], versionInBatOpts, null);
        BatOptionsParseResult fromConfigFile = Parse(["a.txt"], [], "--version\n--bogus");
        BatOptionsParseResult badCommandLine = Parse(["--tabs=x"], versionInBatOpts, null);

        Assert.IsTrue(fromBatOpts.Options!.Version);
        Assert.IsTrue(fromConfigFile.Options!.Version);
        Assert.AreEqual("error: invalid value 'x' for '--tabs <T>': must be a number\n", badCommandLine.ErrorMessage);
    }

    [TestMethod]
    [DataRow(new[] { "cache", "--bogus" }, "error: unexpected argument '--bogus' found\n\nUsage: bat.exe cache [OPTIONS]\n" + CacheFooter)]
    [DataRow(new[] { "cache", "a" }, "error: unexpected argument 'a' found\n\nUsage: bat.exe cache [OPTIONS]\n" + CacheFooter)]
    [DataRow(new[] { "cache", "-c", "--target", "t", "a" }, "error: unexpected argument 'a' found\n\nUsage: bat.exe cache [OPTIONS]\n" + CacheFooter)]
    [DataRow(new[] { "cache", "-c", "-x" }, "error: unexpected argument '-x' found\n\nUsage: bat.exe cache [OPTIONS]\n" + CacheFooter)]
    [DataRow(new[] { "cache", "-b", "--", "a" }, "error: unexpected argument 'a' found\n\nUsage: bat.exe cache [OPTIONS]\n" + CacheFooter)]
    [DataRow(new[] { "cache", "-b", "--clear", "--sourc" }, "error: unexpected argument '--sourc' found\n\n  tip: a similar argument exists: '--source'\n\nUsage: bat.exe cache --build --clear --source <dir>\n" + CacheFooter)]
    [DataRow(new[] { "cache", "--build=x" }, "error: unexpected value 'x' for '--build' found; no more were expected\n\nUsage: bat.exe cache --build\n" + CacheFooter)]
    [DataRow(new[] { "cache", "-b", "--source" }, "error: a value is required for '--source <dir>' but none was supplied\n" + CacheFooter)]
    [DataRow(new[] { "cache", "-b", "-b" }, "error: the argument '--build' cannot be used multiple times\n\nUsage: bat.exe cache [OPTIONS]\n" + CacheFooter)]
    [DataRow(new[] { "cache", "-bc" }, "error: the argument '--build' cannot be used with '--clear'\n\nUsage: bat.exe cache --build\n" + CacheFooter)]
    [DataRow(new[] { "cache", "--blank", "--source", "x" }, "error: the following required arguments were not provided:\n  --build\n\nUsage: bat.exe cache --build --blank --source <dir>\n" + CacheFooter)]
    [DataRow(new[] { "cache", "--acknowledgements", "--target=y" }, "error: the following required arguments were not provided:\n  --build\n\nUsage: bat.exe cache --build --acknowledgements --target <dir>\n" + CacheFooter)]
    [DataRow(new[] { "cache", "--blank", "--hel" }, "error: unexpected argument '--hel' found\n\n  tip: a similar argument exists: '--help'\n\nUsage: bat.exe cache --blank --help\n" + CacheFooter)]
    [DataRow(new[] { "cache", "-b", "--blank", "--help=x" }, "error: unexpected value 'x' for '--help' found; no more were expected\n\nUsage: bat.exe cache --build --blank --help\n" + CacheFooter)]
    public void Parse_CacheCommandLineError_WritesClapsBytesAndExitsTwo(string[] arguments, string expected)
    {
        BatOptionsParseResult result = Parse(arguments);

        Assert.AreEqual(expected, result.ErrorMessage);
        Assert.AreEqual(2, result.ExitCode);
    }

    [TestMethod]
    public void Parse_CacheSubcommand_ReadsItsOptionsAndSkipsConfigAndVariables()
    {
        BatOptionsParseResult result = Parse(
            ["cache", "--build", "--source", "s", "--target=t", "--blank", "--acknowledgements"],
            new Dictionary<string, string> { ["BAT_STYLE"] = "bad" },
            "--bogus");
        BatCacheOptions cleared = Parse("cache", "-c", "-h").Cache!;

        Assert.IsNull(result.Options);
        BatCacheOptions cache = result.Cache!;
        Assert.IsTrue(cache.Build && cache.Blank && cache.Acknowledgements);
        Assert.IsFalse(cache.Clear || cache.Help);
        Assert.AreEqual("s", cache.Source);
        Assert.AreEqual("t", cache.Target);
        Assert.IsTrue(cleared.Clear && cleared.Help);
    }

    [TestMethod]
    [DataRow("cache --clear --target t --blank")]
    [DataRow("cache --target t --blank -c")]
    public void Parse_CacheClear_TakesTheOptionsOfBuildWithoutIt(string arguments)
    {
        BatCacheOptions cache = Parse(arguments.Split(' ')).Cache!;

        Assert.IsTrue(cache.Clear && !cache.Build);
        Assert.AreEqual("t", cache.Target);
    }

    [TestMethod]
    [DataRow("cache -h --bogus", true)]
    [DataRow("cache -hx", true)]
    [DataRow("cache -b -c -h", true)]
    [DataRow("cache --blank --help -h", false)]
    public void Parse_CacheHelp_WinsOverLaterErrorsAndConflicts(string arguments, bool isShort)
    {
        BatCacheOptions cache = Parse(arguments.Split(' ')).Cache!;

        Assert.IsTrue(cache.Help);
        Assert.AreEqual(isShort, cache.ShortHelp);
    }

    [TestMethod]
    public void Parse_CacheWithoutTheSubcommand_IsAFile()
    {
        BatOptionsParseResult result = BatOptionsParser.Parse(Program, ["cache", "-n"], _ => null, UserFileOnly(_ => null), hasCacheSubcommand: false);

        Assert.IsNull(result.Cache);
        CollectionAssert.AreEqual(new[] { "cache" }, result.Options!.Files.ToArray());
        Assert.IsTrue(result.Options.Number);
    }

    [TestMethod]
    public void Parse_CacheNotFirst_IsAFile()
    {
        BatOptions options = ParseOptions("-n", "cache");

        CollectionAssert.AreEqual(new[] { "cache" }, options.Files.ToArray());
    }

    [TestMethod]
    public void Parse_ConfigVariablesAndCommandLine_LaterSourcesWin()
    {
        Dictionary<string, string> variables = new() { ["BAT_STYLE"] = "grid", ["BAT_TABS"] = "2", ["BAT_THEME"] = "env" };

        BatOptions options = Parse(["--tabs", "6", "a.txt"], variables, "# comment\n  --style=numbers  \n\n--theme=config\n--wrap never").Options!;

        CollectionAssert.AreEqual(new[] { "numbers", "grid" }, options.Styles.ToArray());
        Assert.AreEqual(6UL, options.Tabs);
        Assert.AreEqual("env", options.Theme);
        Assert.AreEqual(BatWrapMode.Never, options.Wrap);
    }

    [TestMethod]
    public void Parse_EveryBatVariable_BecomesItsOption()
    {
        Dictionary<string, string> variables = new()
        {
            ["BAT_TABS"] = "3",
            ["BAT_THEME"] = "t",
            ["BAT_THEME_DARK"] = "d",
            ["BAT_THEME_LIGHT"] = "l",
            ["BAT_PAGER"] = "more",
            ["BAT_PAGING"] = "never",
            ["BAT_STYLE"] = "plain",
            ["BAT_WIDTH"] = "12",
        };

        BatOptions options = Parse([], variables, null).Options!;

        Assert.AreEqual(3UL, options.Tabs);
        Assert.AreEqual("t", options.Theme);
        Assert.AreEqual("d", options.ThemeDark);
        Assert.AreEqual("l", options.ThemeLight);
        Assert.AreEqual("more", options.Pager);
        Assert.AreEqual(BatWhen.Never, options.Paging);
        CollectionAssert.AreEqual(new[] { "plain" }, options.Styles.ToArray());
        Assert.AreEqual(new BatTerminalWidth(12, false), options.TerminalWidth);
    }

    [TestMethod]
    public void Parse_BadVariableValue_ReportsItAsItsOption()
    {
        BatOptionsParseResult width = Parse(["--terminal-width=5", "a.txt"], new Dictionary<string, string> { ["BAT_WIDTH"] = "bad" }, null);
        BatOptionsParseResult style = Parse(["a.txt"], new Dictionary<string, string> { ["BAT_STYLE"] = string.Empty }, null);

        Assert.AreEqual("error: invalid value 'bad' for '--terminal-width <width>': must be an offset or number\n", width.ErrorMessage);
        Assert.AreEqual("error: invalid value '' for '--style <components>': Unknown style ''\n", style.ErrorMessage);
    }

    [TestMethod]
    public void Parse_BatOptsSet_ReplacesTheConfigFile()
    {
        BatOptions options = Parse(["a.txt"], new Dictionary<string, string> { ["BAT_OPTS"] = "--style=header", ["BAT_STYLE"] = "grid" }, "-n").Options!;
        BatOptions empty = Parse(["a.txt"], new Dictionary<string, string> { ["BAT_OPTS"] = string.Empty }, "-n").Options!;

        CollectionAssert.AreEqual(new[] { "header", "grid" }, options.Styles.ToArray());
        Assert.IsFalse(options.Number);
        Assert.IsFalse(empty.Number);
    }

    [TestMethod]
    [DataRow("a.txt", false)]
    [DataRow("-n a.txt", true)]
    [DataRow("-b a.txt", true)]
    [DataRow("-n -p a.txt", false)]
    [DataRow("-- -n", false)]
    public void Parse_NumberInTheConfigFileOrBatOpts_TellsWhetherTheCommandLineGaveItToo(string arguments, bool expected)
    {
        string[] typed = arguments.Split(' ');

        Assert.AreEqual(expected, Parse(typed, [], "-n").Options!.NumbersFromCommandLine);
        Assert.AreEqual(expected, Parse(typed, new Dictionary<string, string> { ["BAT_OPTS"] = "-b" }, null).Options!.NumbersFromCommandLine);
    }

    [TestMethod]
    public void Parse_NoConfig_SkipsConfigFileAndBatOptsButKeepsVariables()
    {
        Dictionary<string, string> variables = new() { ["BAT_OPTS"] = "--bogus", ["BAT_STYLE"] = "header" };

        BatOptions options = Parse(["--no-config", "a.txt"], variables, "\"unclosed").Options!;

        CollectionAssert.AreEqual(new[] { "header" }, options.Styles.ToArray());
        Assert.IsTrue(options.NoConfig);
    }

    [TestMethod]
    [DataRow("-n", new[] { "-A", "--show-all=x" }, "error: unexpected value 'x' for '--show-all' found; no more were expected\n\nUsage: bat.exe --show-all [FILE]...\n")]
    [DataRow("-n", new[] { "--show-all=x" }, "error: unexpected value 'x' for '--show-all' found; no more were expected\n\nUsage: bat.exe --show-all [FILE]...\n")]
    [DataRow("-n", new[] { "-p", "--show-all=x" }, "error: unexpected value 'x' for '--show-all' found; no more were expected\n\nUsage: bat.exe --plain... --show-all [FILE]...\n")]
    [DataRow("-n", new[] { "-A", "--number=x" }, "error: unexpected value 'x' for '--number' found; no more were expected\n\nUsage: bat.exe --show-all --number [FILE]...\n")]
    [DataRow("-A", new[] { "-n", "--number=x" }, "error: unexpected value 'x' for '--number' found; no more were expected\n\nUsage: bat.exe --number [FILE]...\n")]
    [DataRow("-L", new[] { "-L", "-n", "--number=x" }, "error: unexpected value 'x' for '--number' found; no more were expected\n\nUsage: bat.exe --list-languages --number [FILE]...\n")]
    [DataRow("-n", new[] { "-A", "--show-all=x", "--bogus" }, "error: unexpected value 'x' for '--show-all' found; no more were expected\n\nUsage: bat.exe --show-all [FILE]...\n")]
    [DataRow("--bogus", new[] { "--number=x" }, "error: unexpected value 'x' for '--number' found; no more were expected\n\nUsage: bat.exe --number [FILE]...\n")]
    [DataRow("--number=y", new[] { "--number=x" }, "error: unexpected value 'x' for '--number' found; no more were expected\n\nUsage: bat.exe --number [FILE]...\n")]
    [DataRow("'unclosed", new[] { "--number=x" }, "error: unexpected value 'x' for '--number' found; no more were expected\n\nUsage: bat.exe --number [FILE]...\n")]
    [DataRow("-n", new[] { "-A", "-l", "rust", "a.txt" }, "error: the argument '--show-all' cannot be used with '--language <language>'\n\nUsage: bat.exe --show-all <FILE>...\n")]
    [DataRow("--bogus", new[] { "-A", "-l", "rust", "a.txt" }, "error: the argument '--show-all' cannot be used with '--language <language>'\n\nUsage: bat.exe --show-all <FILE>...\n")]
    [DataRow("--bogus", new[] { "--wrap=bad" }, "error: invalid value 'bad' for '--wrap <mode>'\n  [possible values: auto, never, character, word]\n")]
    [DataRow("--bogus", new[] { "-l" }, "error: a value is required for '--language <language>' but none was supplied\n")]
    [DataRow("--bogus", new[] { "-L", "-L" }, "error: the argument '--list-languages' cannot be used multiple times\n\n" + MainUsage)]
    [DataRow("-n", new[] { "--no-config", "-A", "--show-all=x" }, "error: unexpected value 'x' for '--show-all' found; no more were expected\n\nUsage: bat.exe --show-all [FILE]...\n")]
    public void Parse_CommandLineAloneFails_ReportsItsErrorBeforeReadingBatOpts(string batOpts, string[] arguments, string expected)
    {
        BatOptionsParseResult result = Parse(arguments, new Dictionary<string, string> { ["BAT_OPTS"] = batOpts }, null);

        Assert.AreEqual(expected, result.ErrorMessage);
        Assert.AreEqual(2, result.ExitCode);
    }

    [TestMethod]
    public void Parse_CommandLineAloneFails_LeavesConfigFileAndVariablesOffTheUsageLine()
    {
        BatOptionsParseResult config = Parse(["-n", "--show-all=x"], [], "-A");
        BatOptionsParseResult configOnly = Parse(["--show-all=x"], [], "-A");
        BatOptionsParseResult tabs = Parse(["--show-all=x"], new Dictionary<string, string> { ["BAT_TABS"] = "4" }, null);

        Assert.AreEqual("error: unexpected value 'x' for '--show-all' found; no more were expected\n\nUsage: bat.exe --number --show-all [FILE]...\n", config.ErrorMessage);
        Assert.AreEqual("error: unexpected value 'x' for '--show-all' found; no more were expected\n\nUsage: bat.exe --show-all [FILE]...\n", configOnly.ErrorMessage);
        Assert.AreEqual("error: unexpected value 'x' for '--show-all' found; no more were expected\n\nUsage: bat.exe --show-all [FILE]...\n", tabs.ErrorMessage);
    }

    [TestMethod]
    public void Parse_CommandLineAloneParsesButBatOptsDoesNot_ReportsTheCombinedError()
    {
        BatOptionsParseResult unknown = Parse(["-A"], new Dictionary<string, string> { ["BAT_OPTS"] = "-n --bogus" }, null);
        BatOptionsParseResult repeated = Parse(["-L"], new Dictionary<string, string> { ["BAT_OPTS"] = "-L" }, null);
        BatOptionsParseResult conflict = Parse(["-l", "rust", "a.txt"], new Dictionary<string, string> { ["BAT_OPTS"] = "-A" }, null);
        BatOptionsParseResult flagValue = Parse(["-A"], new Dictionary<string, string> { ["BAT_OPTS"] = "--number=x" }, null);

        Assert.AreEqual("error: unexpected argument '--bogus' found\n\n  tip: to pass '--bogus' as a value, use '-- --bogus'\n\nUsage: bat.exe --number [FILE]...\n", unknown.ErrorMessage);
        Assert.AreEqual("error: the argument '--list-languages' cannot be used multiple times\n\n" + MainUsage, repeated.ErrorMessage);
        Assert.AreEqual("error: the argument '--show-all' cannot be used with '--language <language>'\n\nUsage: bat.exe --show-all <FILE>...\n", conflict.ErrorMessage);
        Assert.AreEqual("error: unexpected value 'x' for '--number' found; no more were expected\n\nUsage: bat.exe --number [FILE]...\n", flagValue.ErrorMessage);
    }

    [TestMethod]
    public void Parse_BadOptionInConfigFile_IsAClapError()
    {
        BatOptionsParseResult result = Parse(["a.txt"], [], "--bogus");

        Assert.AreEqual("error: unexpected argument '--bogus' found\n\n  tip: to pass '--bogus' as a value, use '-- --bogus'\n\n" + MainUsage, result.ErrorMessage);
    }

    [TestMethod]
    [DataRow("--style \"abc")]
    [DataRow("-n\n--style 'abc")]
    public void Parse_UnclosedQuoteInConfigFile_ExitsOneWithBatsError(string content)
    {
        BatOptionsParseResult result = Parse(["a.txt"], [], content);
        BatOptionsParseResult fromOpts = Parse(["a.txt"], new Dictionary<string, string> { ["BAT_OPTS"] = content }, null);

        Assert.AreEqual("\u001b[31m[bat error]\u001b[0m: Could not parse configuration file\n", result.ErrorMessage);
        Assert.AreEqual(1, result.ExitCode);
        Assert.AreEqual(1, fromOpts.ExitCode);
    }

    [TestMethod]
    public void Parse_ConfigFileWithQuotesAndTrailingComment_SplitsIntoWords()
    {
        BatOptions options = Parse(["a.txt"], [], "--map-syntax \"*.txt:Rust\" --style=header # trailing").Options!;

        CollectionAssert.AreEqual(new[] { "*.txt:Rust" }, options.MapSyntax.ToArray());
        CollectionAssert.AreEqual(new[] { "header" }, options.Styles.ToArray());
    }

    [TestMethod]
    public void Parse_ConfigFilePath_ComesFromBatConfigPathThenBatConfigDirThenTheDefault()
    {
        List<string> read = [];
        string? ReadFile(string path)
        {
            read.Add(path);
            return null;
        }

        _ = BatOptionsParser.Parse(Program, [], name => name == "BAT_CONFIG_PATH" ? "explicit" : null, UserFileOnly(ReadFile));
        _ = BatOptionsParser.Parse(Program, [], name => name == "BAT_CONFIG_DIR" ? "dir" : null, UserFileOnly(ReadFile));
        _ = BatOptionsParser.Parse(Program, [], _ => null, UserFileOnly(ReadFile));

        CollectionAssert.AreEqual(new[] { "system", "explicit", "system", Path.Combine("dir", "config"), "system", Path.Combine("home", "config") }, read);
    }

    [TestMethod]
    public void Parse_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => BatOptionsParser.Parse(null!, [], _ => null, UserFileOnly(_ => null)));
        Assert.ThrowsExactly<ArgumentNullException>(() => BatOptionsParser.Parse(Program, null!, _ => null, UserFileOnly(_ => null)));
        Assert.ThrowsExactly<ArgumentNullException>(() => BatOptionsParser.Parse(Program, [], null!, UserFileOnly(_ => null)));
        Assert.ThrowsExactly<ArgumentNullException>(() => BatOptionsParser.Parse(Program, [], _ => null, null!));
    }

    private static BatOptionsParseResult Parse(params string[] arguments) => Parse(arguments, [], null);

    private static BatOptionsParseResult Parse(string[] arguments, Dictionary<string, string> variables, string? configFile) =>
        BatOptionsParser.Parse(Program, arguments, name => variables.GetValueOrDefault(name), UserFileOnly(path => path == "system" ? null : configFile));

    private static BatConfigFiles UserFileOnly(Func<string, string?> readFile) => new("system", "home", readFile, path => path);

    private static BatOptions ParseOptions(params string[] arguments)
    {
        BatOptionsParseResult result = Parse(arguments);
        Assert.IsNull(result.ErrorMessage, result.ErrorMessage);
        return result.Options!;
    }
}
