using System.Text;
using Snip.Command.Abstractions;
using Snip.Ripgrep.Searcher.Preprocessing;
using Snip.Walk;

namespace Snip.Ripgrep;

/// <summary>Pins what a search prints and how it walks. Every expected text was measured on rg 16.0.0.</summary>
[TestClass]
public sealed class RipgrepRunTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("hello src/main.rs", "    println!(\"hello\");\n")]
    [DataRow("-H hello src/main.rs", "src/main.rs:    println!(\"hello\");\n")]
    [DataRow("-n --trim hello src/main.rs", "2:println!(\"hello\");\n")]
    [DataRow("--column hello src/main.rs", "2:15:    println!(\"hello\");\n")]
    [DataRow("--vimgrep hello docs/readme.md", "docs/readme.md:3:1:hello again hello\ndocs/readme.md:3:13:hello again hello\n")]
    [DataRow("-ob hello docs/readme.md", "21:hello\n33:hello\n")]
    [DataRow("-r <$0>$$ hello docs/readme.md", "<hello>$ again <hello>$\n")]
    [DataRow("-c hello docs/readme.md", "1\n")]
    [DataRow("--count-matches hello docs/readme.md", "2\n")]
    [DataRow("-co hello docs/readme.md", "2\n")]
    [DataRow("-v --count-matches hello docs/readme.md", "2\n")]
    [DataRow("-l hello docs/readme.md", "docs/readme.md\n")]
    [DataRow("-M5 hello docs/readme.md", "[Omitted long matching line]\n")]
    [DataRow("-M0 hello docs/readme.md", "hello again hello\n")]
    [DataRow("-m1 -e world -e hello docs/readme.md", "Hello world\n")]
    [DataRow("-B1 hello docs/readme.md", "Hello world\nhello again hello\n")]
    [DataRow("-n -C1 world docs/readme.md", "1-# Readme\n2:Hello world\n3-hello again hello\n")]
    [DataRow("-n --passthru world docs/readme.md", "1-# Readme\n2:Hello world\n3-hello again hello\n")]
    [DataRow("--field-match-separator \\x41\\0 -n world docs/readme.md", "2A\0Hello world\n")]
    [DataRow("-i -w HELLO docs/readme.md", "Hello world\nhello again hello\n")]
    [DataRow("-S hello docs/readme.md", "Hello world\nhello again hello\n")]
    [DataRow("-x hello src/sub/deep.txt", "hello\n")]
    [DataRow("-w -x hello src/sub/deep.txt", "hello\n")]
    [DataRow("--crlf hello$ src/sub/deep.txt", "hello\n")]
    [DataRow("-P (h)e(l)\\2o src/sub/deep.txt", "hello\n")]
    [DataRow("--engine auto (?=h)hello src/sub/deep.txt", "hello\n")]
    [DataRow("--engine auto hello src/sub/deep.txt", "hello\n")]
    [DataRow("--no-unicode \\w+ src/sub/deep.txt", "hello\n")]
    [DataRow("--no-pcre2-unicode hello src/sub/deep.txt", "hello\n")]
    [DataRow("--max-bytes 12 -i hello docs/readme.md", null)]
    public void Run_OneFile_PrintsWhatRgPrints(string arguments, string? expected)
    {
        RunResult result = fixture.Run(arguments);

        // A path on the command line is printed as given.
        Assert.AreEqual(new RunResult(expected is null ? 1 : 0, expected ?? string.Empty, string.Empty), result);
    }

    [TestMethod]
    [DataRow("--no-unicode", "caf\n")]
    [DataRow("--no-pcre2-unicode", "caf\n")]
    [DataRow("--no-unicode --pcre2-unicode", "caf\u00e9\n")]
    [DataRow("--no-pcre2-unicode --unicode", "caf\u00e9\n")]
    [DataRow("--pcre2-unicode --no-unicode", "caf\n")]
    [DataRow("--unicode --no-pcre2-unicode", "caf\n")]
    public void Run_UnicodeFlags_TheLastOneDecidesForEitherEngine(string flags, string expected)
    {
        fixture.Write("cafe.txt", Encoding.UTF8.GetBytes("caf\u00e9\n"));

        Assert.AreEqual(expected, fixture.Run(flags + " -o \\w+ cafe.txt").Output);
        Assert.AreEqual(expected, fixture.Run(flags + " -P -o \\w+ cafe.txt").Output);
    }

    [TestMethod]
    [DataRow("${1}x|$1x|${}|${a b}|$9|$$1|${ 1}|$-", "(\\w+) (\\w+)", "", "onex||${}|${a b}||$1|${ 1}|$-\n")]
    [DataRow("$2 $1", "(\\w+) (\\w+)", "", "two one\n")]
    [DataRow("$2-$w-$1", "(\\w+) (?P<w>\\w+)", "", "two-two-one\n")]
    [DataRow("$2-$w-$1", "(?P<w>\\w+) (\\w+)", "-P", "two-one-one\n")]
    [DataRow("$first", "(?P<first>o)", "--no-unicode", "one two\n")]
    [DataRow("$w-$2-$9", "(o)(?P<w>n)", "--json", "\"replacement\":{\"text\":\"n-n-\"}")]
    [DataRow("$w-$1-$9", "(o)(?<w>n)", "--json -P", "\"replacement\":{\"text\":\"n-o-\"}")]
    public void Run_ReplaceWithGroups_PrintsWhatRgPrints(string template, string pattern, string options, string expected)
    {
        fixture.Write("words.txt", "one two\n");

        RunResult result = fixture.Run([.. options.Split(' ', StringSplitOptions.RemoveEmptyEntries), "-r", template, pattern, "words.txt"]);

        Assert.AreEqual(0, result.ExitCode, result.Error);
        Assert.AreEqual(expected, options.StartsWith("--json", StringComparison.Ordinal) && result.Output.Contains(expected, StringComparison.Ordinal) ? expected : result.Output);
    }

    [TestMethod]
    [DataRow("-l hello --sort path", "docs/readme.md\nsrc/main.rs\nsrc/sub/deep.txt\n")]
    [DataRow("--files-without-match hello --sort path docs bin.dat", "bin.dat\n")]
    [DataRow("-c --include-zero hello --sort path docs src", "docs/readme.md:1\nsrc/main.rs:1\nsrc/sub/deep.txt:1\n")]
    [DataRow("-0l hello docs --sort path", "docs/readme.md\0")]
    [DataRow("--heading hello src --sort path", "src/main.rs\n    println!(\"hello\");\n\nsrc/sub/deep.txt\nhello\n")]
    [DataRow("--heading -I hello src --sort path", "    println!(\"hello\");\n\nhello\n")]
    [DataRow("-A1 hello src --sort path", "src/main.rs:    println!(\"hello\");\nsrc/main.rs-}\n--\nsrc/sub/deep.txt:hello\n")]
    [DataRow("-A1 --no-context-separator hello src --sort path", "src/main.rs:    println!(\"hello\");\nsrc/main.rs-}\nsrc/sub/deep.txt:hello\n")]
    [DataRow("-I hello src --sort path", "    println!(\"hello\");\nhello\n")]
    public void Run_SeveralFiles_PrintsWhatRgPrints(string arguments, string expected) =>
        Assert.AreEqual(new RunResult(0, RipgrepFixture.Native(expected), string.Empty), fixture.Run(arguments));

    [TestMethod]
    public void Run_PathSeparator_ReplacesThePlatforms()
    {
        Assert.AreEqual("docs/readme.md:1\n", fixture.Run("--path-separator / -c hello docs").Output);
        Assert.AreEqual(RipgrepFixture.Native("docs/readme.md:1\n"), fixture.Run(["--path-separator", string.Empty, "-c", "hello", "docs"]).Output);
    }

    [TestMethod]
    public void Run_ToATerminal_PrintsHeadingsAndLineNumbers()
    {
        fixture.Environment = fixture.Environment with { OutputIsTerminal = _ => true };

        Assert.AreEqual(RipgrepFixture.Native("docs/readme.md\n3:hello again hello\n"), fixture.Run("--color=never hello docs").Output);
        Assert.AreEqual("a hello\n", fixture.Run(["--color=never", "hello"], "a hello\n").Output);
    }

    [TestMethod]
    [DataRow("hel bin.dat", "binary file matches (found \"\\0\" byte around offset 3)\n")]
    [DataRow("-H hel bin.dat", "bin.dat: binary file matches (found \"\\0\" byte around offset 3)\n")]
    [DataRow("-c hel bin.dat", "1\n")]
    [DataRow("-l hel bin.dat", "bin.dat\n")]
    [DataRow("-a hel bin.dat", "hel\0lo\n")]
    [DataRow("--no-mmap hel bin.dat", "binary file matches (found \"\\0\" byte around offset 3)\n")]
    [DataRow("--binary hel -g *.dat", "bin.dat: binary file matches (found \"\\0\" byte around offset 3)\n")]
    public void Run_BinaryFile_SaysThatItMatches(string arguments, string expected) =>
        Assert.AreEqual(new RunResult(0, expected, string.Empty), fixture.Run(arguments));

    [TestMethod]
    [DataRow("hel -g *.dat")]
    [DataRow("-c hel -g *.dat")]
    public void Run_BinaryFileFoundByTheWalk_IsNotSearched(string arguments) =>
        Assert.AreEqual(new RunResult(1, string.Empty, string.Empty), fixture.Run(arguments));

    [TestMethod]
    public void Run_WalkedFileWithALateNul_WarnsAfterItsMatches()
    {
        fixture.Write("late/late.bin", "hello\n" + new string('x', 70_000) + "\n\0\nhello\n");

        RunResult lines = fixture.Run("hello late");
        RunResult count = fixture.Run("-c hello late");
        RunResult mapped = fixture.Run("--mmap -A1 -M9 hello|\\x00 late/late.bin --text");

        Assert.AreEqual(
            RipgrepFixture.Native("late/late.bin:hello\n") + RipgrepFixture.Native("late/late.bin") + ": WARNING: stopped searching binary file after match (found \"\\0\" byte around offset 70007)\n",
            lines.Output);
        Assert.AreEqual(new RunResult(1, string.Empty, string.Empty), count);
        Assert.AreEqual(0, mapped.ExitCode);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.OSX, IgnoreMessage = "rg never maps files on macOS.")]
    public void Run_MappedWalkedFileWithANulInAReportedLine_StopsThere()
    {
        fixture.Write("late/late.bin", "hello\n" + new string('x', 70_000) + "\na\0hello\nhello\n");
        string path = RipgrepFixture.Native("late/late.bin");

        Assert.AreEqual(new RunResult(0, path + ":hello\n" + path + ": WARNING: stopped searching binary file after match (found \"\\0\" byte around offset 70008)\n", string.Empty), fixture.Run("--mmap hello late"));
        Assert.AreEqual(new RunResult(1, string.Empty, string.Empty), fixture.Run("--mmap -c hello late"));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.OSX, IgnoreMessage = "rg never maps files on macOS.")]
    public void Run_MappedNamedFileWithANulInContext_ReplacesTheRestByTheMessage()
    {
        fixture.Write("ctx.bin", "hello\n" + new string('x', 70_000) + "\nhello\nb\0\nhello\n");
        const string Message = "binary file matches (found \"\\0\" byte around offset 70014)\n";

        Assert.AreEqual("hello\n[Omitted long context line]\nhello\n" + Message, fixture.Run("--mmap -A1 -M9 hello ctx.bin").Output);
        Assert.AreEqual("3\n", fixture.Run("--mmap -c -A1 hello ctx.bin").Output);
    }

    [TestMethod]
    public void Run_ContextWithAGap_SeparatesTheGroups()
    {
        fixture.Write("gap.txt", "a\nb\nc\nd\ne\nf\ng");

        Assert.AreEqual("1:a\n2-b\n--\n6-f\n7:g\n", fixture.Run("-n -C1 a|g gap.txt").Output);
        Assert.AreEqual("gap.txt:7:1:g\n", fixture.Run("--vimgrep g gap.txt").Output);
        Assert.AreEqual("gap.txt:7:g\n", fixture.Run("-H --no-column -n g gap.txt").Output);
    }

    [TestMethod]
    public void Run_MoreThanTenFiles_FindsTheSame()
    {
        string[] arguments = ["-c", "hello", "--sort", "path", .. Enumerable.Repeat("docs/readme.md", 11)];

        Assert.AreEqual(string.Concat(Enumerable.Repeat("docs/readme.md:1\n", 11)), fixture.Run(arguments).Output);
    }

    [TestMethod]
    public void Run_HeadingWithABinaryMessage_SeparatesItAsRgsThreadsDo()
    {
        string serial = fixture.Run("--heading -A1 hel bin.dat docs --sort path").Output;
        string binaryLast = fixture.Run("--heading hel docs bin.dat --sort path").Output;
        string parallel = fixture.Run("--heading hel bin.dat docs").Output;

        const string Message = "bin.dat: binary file matches (found \"\\0\" byte around offset 3)\n";
        string found = RipgrepFixture.Native("docs/readme.md\n") + "hello again hello\n";
        Assert.AreEqual(Message + "\n" + found, serial);
        Assert.AreEqual(found + Message, binaryLast);
        Assert.IsTrue(parallel == Message + "\n" + found || parallel == found + "\n" + Message, parallel);
    }

    [TestMethod]
    [DataRow("--stats hello docs/readme.md", "hello again hello\n", 1, 2, 18, 39)]
    [DataRow("--stats -c hello docs/readme.md", "1\n", 1, 2, 0, 39)]
    [DataRow("--stats -q hello docs/readme.md", "", 1, 2, 0, 39)]
    [DataRow("--stats -m1 world docs/readme.md", "Hello world\n", 1, 1, 12, 21)]
    public void Run_Stats_PrintsTheTotals(string arguments, string lines, int matchedLines, int matches, int printed, int searched)
    {
        fixture.Environment = fixture.Environment with { Clock = new StoppedClock() };

        RunResult result = fixture.Run(arguments);

        string totals = $"\n{matches} matches\n{matchedLines} matched lines\n1 files contained matches\n1 files searched\n{printed} bytes printed\n{searched} bytes searched\n"
            + "0.000000 seconds spent searching\n0.000000 seconds total\n";
        Assert.AreEqual(new RunResult(0, lines + totals, string.Empty), result);
    }

    [TestMethod]
    public void Run_StatsOnSeveralThreads_SeparatesTheTotals()
    {
        fixture.Environment = fixture.Environment with { Clock = new StoppedClock() };

        string output = fixture.Run("--stats --heading hello docs").Output;

        StringAssert.StartsWith(output, RipgrepFixture.Native("docs/readme.md\n") + "hello again hello\n\n\n2 matches\n");
    }

    [TestMethod]
    [DataRow("bom.txt", "\u00EF\u00BB\u00BFhello\nzz\n", "--stats hello", 9)]
    [DataRow("bom.txt", "\u00EF\u00BB\u00BFhello\nzz\n", "--stats -E none hello", 12)]
    [DataRow("nul.txt", "zz\0\nhello\nzz\nzz\n", "--stats --no-mmap hello", 10)]
    [DataRow("long.txt", "hello\nhello\n", "--stats --max-bytes 6 hello", 6)]
    public void Run_Stats_CountsTheBytesSearched(string name, string contents, string arguments, int searched)
    {
        fixture.Write(name, contents);

        StringAssert.Contains(fixture.Run($"{arguments} {name}").Output, $"\n{searched} bytes searched\n");
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.OSX, IgnoreMessage = "rg never maps files on macOS.")]
    public void Run_StatsOfAMappedFileWithANul_CountsTheBytesBeforeIt()
    {
        fixture.Write("nul.txt", "zz\0\nhello\nzz\nzz\n");

        StringAssert.Contains(fixture.Run("--stats hello nul.txt").Output, "\n2 bytes searched\n");
    }

    [TestMethod]
    [DataRow("--stats hello late", 65523)]
    [DataRow("--stats -A3 hello late", 65506)]
    [DataRow("--stats --binary -c hello late", 348770)]
    [DataRow("--stats hello utf16.txt", 12)]
    [DataRow("--stats -a hello utf16.txt", 12)]
    [DataRow("--stats hello empty.txt", 0)]
    public void Run_StatsOfBinaryAndUtf16Files_CountsTheBytesAsRipgrepDoes(string arguments, int searched)
    {
        string text = NumberedLines();
        fixture.Write("late/late.bin", text[..100_000] + "\0" + text[100_001..]);
        fixture.Write("utf16.txt", [0xFF, 0xFE, .. Encoding.Unicode.GetBytes("hello\nzz\n"), 0x41]);
        fixture.Write("empty.txt", string.Empty);

        StringAssert.Contains(fixture.Run(arguments).Output, $"\n{searched} bytes searched\n");
    }

    [TestMethod]
    [DataRow(true, 12284)]
    [DataRow(false, 8188)]
    public void Run_StatsOfStandardInput_IsReadInThePiecesRustBuffers(bool isWindows, int searched)
    {
        fixture.Environment = fixture.Environment with { IsWindows = isWindows };

        StringAssert.Contains(fixture.Run(["--stats", "-v", "-m1", "hello", "-"], NumberedLines()).Output, $"\n{searched} bytes searched\n");
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.OSX, IgnoreMessage = "rg never maps files on macOS.")]
    public void Run_MappedWalkedFileWithANulInContextAfterAGap_PrintsTheSeparatorBeforeTheMessage()
    {
        fixture.Write("late/late.bin", "hello\n" + new string('x', 70_000) + "\na\0b\nhello\n");
        string path = RipgrepFixture.Native("late/late.bin");

        Assert.AreEqual(
            path + ":hello\n--\n" + path + ": WARNING: stopped searching binary file after match (found \"\\0\" byte around offset 70008)\n",
            fixture.Run("--mmap -B1 hello late").Output);
    }

    [TestMethod]
    public void Run_Json_PrintsMessagesAndTotals()
    {
        fixture.Environment = fixture.Environment with { Clock = new StoppedClock() };

        RunResult result = fixture.Run("--json hello src/sub/deep.txt");
        RunResult quiet = fixture.Run("--json -q hello src/sub/deep.txt");

        string[] lines = result.Output.Split('\n');
        Assert.AreEqual(0, result.ExitCode);
        StringAssert.StartsWith(lines[0], "{\"type\":\"begin\",\"data\":{\"path\":{\"text\":\"src/sub/deep.txt\"}}}");
        StringAssert.Contains(lines[1], "\"submatches\":[{\"match\":{\"text\":\"hello\"},\"start\":0,\"end\":5}]");
        StringAssert.Contains(lines[3], "\"type\":\"summary\"");
        Assert.HasCount(2, quiet.Output.Split('\n'));
        StringAssert.Contains(quiet.Output, "\"searches_with_match\":1");
    }

    [TestMethod]
    public void Run_BytesThatAreNotUtf8_KeepTheMatchesInPlace()
    {
        fixture.Write("latin.txt", "caf\u00E9 \u00C3\u00A9 \u00F0\u009F\u0098\u0080 hello\n");

        Assert.AreEqual("13:hello\n", fixture.Run("-ob hello latin.txt").Output);
        StringAssert.EndsWith(fixture.Run("-E latin1 hello latin.txt").Output, " hello\n");
    }

    [TestMethod]
    public void Run_Utf16File_IsDecodedByItsByteOrderMark()
    {
        fixture.Write("wide.txt", [0xFF, 0xFE, .. Encoding.Unicode.GetBytes("hello\n")]);
        fixture.Write("big.txt", [0xFE, 0xFF, .. Encoding.BigEndianUnicode.GetBytes("hello\n")]);

        Assert.AreEqual("wide.txt:hello\nbig.txt:hello\n", fixture.Run("hello wide.txt big.txt --sort path").Output);
    }

    [TestMethod]
    public void Run_StandardInput_IsSearchedWhenReadableOrNamed()
    {
        Assert.AreEqual(new RunResult(0, "a hello\n", string.Empty), fixture.Run(["hello"], "a hello\nzz\n"));
        Assert.AreEqual("<stdin>:a hello\n", fixture.Run(["-H", "hello"], "a hello\n").Output);
        Assert.AreEqual(1, fixture.Run(["hello", "-"], "zz\n").ExitCode);
        Assert.AreEqual(RipgrepFixture.Native("<stdin>:1\ndocs/readme.md:1"), fixture.Run(["-c", "hello", "-", "docs"], "hello\n").SortedOutput);
        Assert.AreEqual(4, fixture.Run(["--files"], "a hello\n").Output.Count(character => character == '\n'));
    }

    [TestMethod]
    [DataRow("-f - src/main.rs", "hello\n", "    println!(\"hello\");\n")]
    [DataRow("-f patterns -e hello src/main.rs", "", "    println!(\"hello\");\n")]
    [DataRow("-f - docs/readme.md", "world\nworld\n", "Hello world\n")]
    [DataRow("-c hello --in list", "", "docs/readme.md:1\n")]
    [DataRow("-c hello --in0 list0 --sort path", "", "docs/readme.md:1\nsrc/main.rs:1\n")]
    [DataRow("-c hello --in -", "docs/readme.md\n", "1\n")]
    [DataRow("-c hello --in -", "docs/readme.md", "1\n")]
    public void Run_PatternsAndPathsFromFiles_AreRead(string arguments, string input, string expected)
    {
        fixture.Write("patterns", "hello\n");
        fixture.Write("list", "docs/readme.md\r\nbin.dat\n");
        fixture.Write("list0", "docs/readme.md\0src/main.rs\0");

        Assert.AreEqual(new RunResult(0, expected, string.Empty), fixture.Run(arguments.Split(' '), input));
    }

    [TestMethod]
    [DataRow("-f nosuch", "rg: nosuch: {0}\n")]
    [DataRow("--in nosuch x", "rg: nosuch: {0}\n")]
    [DataRow("-f - -", "rg: error: attempted to read patterns or input file paths from stdin while also searching stdin\n")]
    [DataRow("-f - -f -", "rg: error reading -f/--file from stdin: stdin has already been consumed\n")]
    [DataRow("hello - -", "rg: error: attempted to read from stdin: stdin has already been consumed\n")]
    [DataRow("hello --in - --in -", "rg: error: attempted to read --in from stdin: stdin has already been consumed\n")]
    [DataRow("hello --in empty", "rg: when --in or --in0 are used, ripgrep requires at least one path\n")]
    [DataRow("hello --in bin.dat", "rg: bin.dat: file contains a NUL byte, did you intend to use --in0 instead of --in?\n")]
    [DataRow("-P (", "rg: PCRE2: error compiling pattern at offset 5: missing closing parenthesis\n")]
    public void Run_InputThatCannotBeUsed_PrintsWhyAndExits2(string arguments, string error)
    {
        fixture.Write("empty", string.Empty);

        RunResult result = fixture.Run(arguments.Split(' '), "src/main.rs\n");

        Assert.AreEqual(new RunResult(2, string.Empty, error.Replace("{0}", RipgrepFixture.NotFound, StringComparison.Ordinal)), result);
    }

    [TestMethod]
    public void Run_PatternNeedingPcre2_SuggestsIt()
    {
        StringAssert.EndsWith(
            fixture.Run("(l)\\1 src").Error,
            "error: backreferences are not supported\n\nConsider enabling PCRE2 with the --pcre2 flag, which can handle backreferences\nand look-around.\n");
        StringAssert.EndsWith(
            fixture.Run("(?=l) src").Error,
            "look-ahead and look-behind, is not supported\n\nConsider enabling PCRE2 with the --pcre2 flag, which can handle backreferences\nand look-around.\n");
    }

    [TestMethod]
    public void Run_NeitherEngineTakesThePattern_PrintsBothErrors()
    {
        RunResult result = fixture.Run("--engine auto ( src");

        string divider = new('~', 79);
        Assert.AreEqual(2, result.ExitCode);
        StringAssert.StartsWith(result.Error, $"rg: regex could not be compiled with either the default regex engine or with PCRE2.\n\ndefault regex engine error:\n{divider}\nregex parse error:\n");
        StringAssert.EndsWith(result.Error, $"\n{divider}\n\nPCRE2 regex engine error:\nPCRE2: error compiling pattern at offset 5: missing closing parenthesis\n");
    }

    [TestMethod]
    public void Run_RegexSyntaxNotTranslated_IsRefused()
    {
        RunResult result = fixture.Run("[a-z&&[^h]]ello src");

        Assert.AreEqual(2, result.ExitCode);
        StringAssert.StartsWith(result.Error, "snip search: snip does not yet translate");
    }

    [TestMethod]
    [DataRow("x", "invalid digit found in string")]
    [DataRow("+", "invalid digit found in string")]
    [DataRow("", "cannot parse integer from empty string")]
    [DataRow("+99999999999999999999999", "number too large to fit in target type")]
    public void Run_ThreadsVariableNotANumber_IsAnError(string value, string reason)
    {
        fixture.Variables["RIPGREP_THREADS"] = value;

        Assert.AreEqual(new RunResult(2, string.Empty, $"rg: invalid RIPGREP_THREADS value: \"{value}\": {reason}\n"), fixture.Run("--files"));
    }

    [TestMethod]
    [DataRow("0", "-c hello docs")]
    [DataRow("+3", "-c hello docs")]
    [DataRow("2", "-c hello docs -j0")]
    [DataRow("bad", "-c hello docs -j2")]
    public void Run_ThreadsGivenEitherWay_FindTheSame(string variable, string arguments)
    {
        fixture.Variables["RIPGREP_THREADS"] = variable;

        Assert.AreEqual(new RunResult(0, RipgrepFixture.Native("docs/readme.md:1\n"), string.Empty), fixture.Run(arguments));
    }

    [TestMethod]
    public void Run_EmptyPath_IsNotFound()
    {
        fixture.Write("list", "\ndocs\n");

        RunResult result = fixture.Run("-c hello --in list");

        string reason = OperatingSystem.IsWindows() ? "The system cannot find the path specified. (os error 3)" : "No such file or directory (os error 2)";
        Assert.AreEqual(new RunResult(2, RipgrepFixture.Native("docs/readme.md:1\n"), $"rg: : {reason}\n"), result);
        Assert.AreEqual(2, fixture.Run(["hello", string.Empty]).ExitCode);
        Assert.AreEqual(2, fixture.Run(["hello", string.Empty, "-j2"]).ExitCode);
    }

    [TestMethod]
    public void Run_PathThatCannotBeRead_IsReported()
    {
        string path = fixture.Write("docs/locked.txt", "hello\n");
        using FileStream locked = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        RunResult lines = fixture.Run("hello docs");
        RunResult json = fixture.Run("--json hello docs/locked.txt");
        RunResult count = fixture.Run("-c hello docs/locked.txt");

        Assert.AreEqual(2, lines.ExitCode);
        Assert.AreEqual(RipgrepFixture.Native("docs/readme.md:hello again hello\n"), lines.Output);
        StringAssert.StartsWith(lines.Error, "rg: " + RipgrepFixture.Native("docs/locked.txt: "));
        Assert.AreEqual(2, json.ExitCode);
        Assert.AreEqual(new RunResult(2, string.Empty, count.Error), count);
    }

    [TestMethod]
    [DataRow("modified")]
    [DataRow("accessed")]
    [DataRow("created")]
    public void Run_SortByTime_OrdersFilesByIt(string key)
    {
        SetTimes("docs/readme.md", 2);
        SetTimes("src/main.rs", 3);
        SetTimes("src/sub/deep.txt", 1);

        string ascending = fixture.Run($"--files docs src --sort {key}").Output;
        string descending = fixture.Run($"--files docs src --sortr {key}").Output;

        // Unix cannot set a file's creation time.
        if (key != "created" || OperatingSystem.IsWindows())
        {
            Assert.AreEqual(RipgrepFixture.Native("src/sub/deep.txt\ndocs/readme.md\nsrc/main.rs\n"), ascending);
            Assert.AreEqual(RipgrepFixture.Native("src/main.rs\ndocs/readme.md\nsrc/sub/deep.txt\n"), descending);
        }
    }

    [TestMethod]
    public void Run_SortByTimeWithStandardInput_PutsItLastAndReversedFirst()
    {
        Assert.AreEqual(RipgrepFixture.Native("docs/readme.md\n<stdin>\n"), fixture.Run(["-l", "hello", "-", "docs", "--sort", "modified"], "hello\n").Output);
        Assert.AreEqual(RipgrepFixture.Native("<stdin>\ndocs/readme.md\n"), fixture.Run(["-l", "hello", "docs", "-", "--sortr", "modified"], "hello\n").Output);
    }

    [TestMethod]
    public void Run_OutputFileInTheTree_IsNotSearched()
    {
        string output = fixture.Write("docs/out.txt", "hello\n");
        fixture.Environment = fixture.Environment with { FindOutputFile = _ => new DiskWalkFileSystem().Follow(output).Identity };

        Assert.AreEqual(RipgrepFixture.Native("docs/readme.md:1\n"), fixture.Run("-c hello docs").Output);
        Assert.AreEqual(RipgrepFixture.Native("docs/out.txt\ndocs/readme.md"), fixture.Run("--files docs").SortedOutput);
    }

    [TestMethod]
    public void Run_NotARegularFile_IsNotSearched()
    {
        fixture.Environment = fixture.Environment with { IsRegularFile = path => !path.EndsWith("main.rs", StringComparison.Ordinal) };

        Assert.AreEqual(RipgrepFixture.Native("src/sub/deep.txt\n"), fixture.Run("-l hello src").Output);
    }

    [TestMethod]
    public void Run_Preprocessor_SearchesItsOutput()
    {
        FakeStarter starter = new("from the program: hello\n", exitCode: 0);
        fixture.Environment = fixture.Environment with { Programs = new ExecutableResolver(false, null, _ => true), ProgramStarter = starter };

        RunResult all = fixture.Run("--pre convert hello docs/readme.md");
        RunResult some = fixture.Run("--pre convert --pre-glob *.txt hello src --sort path");

        Assert.AreEqual(new RunResult(0, "from the program: hello\n", string.Empty), all);
        Assert.AreEqual(RipgrepFixture.Native("src/main.rs:    println!(\"hello\");\nsrc/sub/deep.txt:from the program: hello\n"), some.Output);
    }

    [TestMethod]
    public void Run_PreprocessorFails_IsReported()
    {
        fixture.Environment = fixture.Environment with { Programs = new ExecutableResolver(false, null, _ => true), ProgramStarter = new FakeStarter("zz\n", exitCode: 1) };

        RunResult result = fixture.Run("--pre convert hello docs/readme.md");

        Assert.AreEqual(2, result.ExitCode);
        StringAssert.StartsWith(result.Error, "rg: docs/readme.md: ");
    }

    [TestMethod]
    public void Run_PreprocessorThatCannotBeUsed_PrintsWhy()
    {
        fixture.Environment = fixture.Environment with { Programs = new ExecutableResolver(true, string.Empty, _ => false) };

        Assert.AreEqual("rg: nosuchp: could not find executable in PATH\n", fixture.Run("--pre nosuchp hello").Error);
        fixture.Environment = fixture.Environment with { Programs = new ExecutableResolver(false, null, _ => true) };
        Assert.AreEqual("rg: error parsing glob '{a': unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)\n", fixture.Run("--pre p --pre-glob {a hello").Error);
    }

    [TestMethod]
    public void Run_SearchZip_ReadsOtherFilesAsTheyAre()
    {
        Assert.AreEqual("hello\n", fixture.Run("-z hello src/sub/deep.txt").Output);
        Assert.AreEqual("hello\n", fixture.Run(["-z", "--pre", string.Empty, "hello", "src/sub/deep.txt"]).Output);
    }

    [TestMethod]
    public void Run_SearchZip_DecompressesAFileItKnowsByItsMagicNumber()
    {
        fixture.Write("notes.dat", [0x1F, 0x8B, 8, 0]);
        fixture.Environment = fixture.Environment with { Programs = new ExecutableResolver(false, null, _ => true), ProgramStarter = new FakeStarter("unpacked hello\n", exitCode: 0) };

        Assert.AreEqual(new RunResult(0, "unpacked hello\n", string.Empty), fixture.Run("-z hello notes.dat"));
    }

    private void SetTimes(string path, int day)
    {
        string full = Path.Join(fixture.Root, path);
        DateTime time = new(2024, 1, day, 0, 0, 0, DateTimeKind.Utc);
        File.SetCreationTimeUtc(full, time);
        File.SetLastWriteTimeUtc(full, time);
        File.SetLastAccessTimeUtc(full, time);
    }

    /// <summary>A clock that never moves.</summary>
    private sealed class StoppedClock : TimeProvider
    {
        public override long GetTimestamp() => 0;
    }

    /// <summary>Starts a program that prints one text and exits.</summary>
    private sealed class FakeStarter(string output, int exitCode) : IChildProcessStarter
    {
        public IChildProcess Start(ChildProcessCommand command) => new FakeProcess(output, exitCode);
    }

    private sealed class FakeProcess(string output, int exitCode) : IChildProcess
    {
        public Stream StandardOutput { get; } = new MemoryStream(Encoding.UTF8.GetBytes(output));

        public byte[] ReadStandardError() => [];

        public int CloseOutputAndWaitForExit() => exitCode;

        public void Dispose()
        {
        }
    }

    [TestMethod]
    [DataRow("hello docs/readme.md", 0, 0, DisplayName = "one file, all still held back")]
    [DataRow("--line-buffered hello docs/readme.md", 0, 1, DisplayName = "one file, --line-buffered")]
    [DataRow("--json hello docs/readme.md", 0, 0, DisplayName = "one file, --json, all still held back")]
    [DataRow("hello large.txt", 0, 1, DisplayName = "one large file")]
    [DataRow("--json hello large.txt", 0, 1, DisplayName = "one large file, --json")]
    [DataRow("--passthru zzz large.txt", 0, 1, DisplayName = "one large file without a match")]
    [DataRow("-c hello large.txt", 0, 0, DisplayName = "one large file, -c")]
    [DataRow("-j1 hello docs src", 0, 0, DisplayName = "one thread, all still held back")]
    [DataRow("-j1 --line-buffered hello docs src", 0, 1, DisplayName = "one thread, --line-buffered, gone before the first file")]
    [DataRow("-j1 --line-buffered hello docs src", 1, 0, DisplayName = "one thread, --line-buffered, gone after the first file")]
    [DataRow("-j1 hello large.txt docs", 0, 1, DisplayName = "one thread, gone during the first file")]
    [DataRow("-j1 hello docs large.txt", 0, 0, DisplayName = "one thread, gone during the second file")]
    [DataRow("--sort path hello docs large.txt", 0, 0, DisplayName = "--sort, gone during the second file")]
    [DataRow("hello docs src", 0, 0, DisplayName = "several threads")]
    [DataRow("-c hello docs src", 0, 0, DisplayName = "several threads, -c")]
    [DataRow("-j1 --files docs src", 0, 0, DisplayName = "--files")]
    public void Run_ReaderOfThePipeGoes_ExitsAsRgDoes(string arguments, int writesRead, int expectedExitCode)
    {
        fixture.Write("large.txt", string.Concat(Enumerable.Repeat("a hello\n", 3_000)));
        using StreamWriter output = new(new PipeReadFor(writesRead));
        using StringWriter error = new();

        int exitCode = new RipgrepCommand(() => fixture.Environment).Run(new SnipInvocation(arguments.Split(' '), TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(expectedExitCode, exitCode);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void Run_ReaderOfThePipeGoesOnSeveralThreads_StillReportsAMissingPath()
    {
        using StreamWriter output = new(new PipeReadFor(0));
        using StringWriter error = new();

        int exitCode = new RipgrepCommand(() => fixture.Environment).Run(
            new SnipInvocation(["hello", "docs/readme.md", "src/main.rs", "nofile"], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual($"rg: nofile: {RipgrepFixture.NotFound}\n", error.ToString());
    }

    // 20,000 lines, "hello" on one in a thousand: 348,770 bytes.
    private static string NumberedLines() =>
        string.Concat(Enumerable.Range(0, 20_000).Select(number => number % 1000 == 5 ? $"hello {number}\n" : $"line {number} filler\n"));
}
