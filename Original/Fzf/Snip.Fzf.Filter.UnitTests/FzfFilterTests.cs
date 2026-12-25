using Snip.Fzf.Algorithm;
using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

// Every expectation was measured with the pinned fzf 0.76.0 (Fzf.md's Filter mode table and BL-078's notes).
[TestClass]
public sealed class FzfFilterTests
{
    private static readonly FzfFieldDelimiter Slash = FzfFieldDelimiter.FromOption("/");

    [TestMethod]
    [DataRow("main", "Main.go\nsrc/main.rs\n")]
    [DataRow("Main", "Main.go\n")]
    [DataRow("mn", "Main.go\nsrc/main.rs\n")]
    [DataRow("'rs", "src/main.rs\nsrc/sub/lib.rs\n")]
    [DataRow("^src", "src/main.rs\nsrc/sub/lib.rs\n")]
    [DataRow(".rs$", "src/main.rs\nsrc/sub/lib.rs\n")]
    [DataRow("!rs", "docs/readme.md\ndata.json\nMain.go\n")]
    [DataRow("json | md", "data.json\ndocs/readme.md\n")]
    public async Task RunAsync_TableQuery_PrintsMatchesInFzfOrderAndExitsZero(string query, string expected)
    {
        (int exitCode, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, query);

        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("zzz")]
    [DataRow("(")]
    public async Task RunAsync_NothingMatches_PrintsNothingAndExitsOne(string query)
    {
        (int exitCode, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, query);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow(FzfCaseMode.Ignore, "Main.go\nsrc/main.rs\n")]
    [DataRow(FzfCaseMode.Respect, "src/main.rs\n")]
    public async Task RunAsync_CaseMode_FollowsTheQuerySettings(FzfCaseMode caseMode, string expected)
    {
        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "main", querySettings: new FzfQuerySettings { CaseMode = caseMode });

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public async Task RunAsync_ExactQuery_DoesNotMatchFuzzily()
    {
        (int exitCode, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "mn", querySettings: new FzfQuerySettings { Fuzzy = false });

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_PathScheme_RanksTheFileNameMatchFirst()
    {
        FzfQuerySettings querySettings = new() { Scheme = ScoringScheme.FromName("path")! };

        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "rs", new FzfFilterSettings { Tiebreak = [FzfTiebreak.Pathname, FzfTiebreak.Length] }, querySettings);

        Assert.AreEqual("src/sub/lib.rs\nsrc/main.rs\n", output);
    }

    [TestMethod]
    public async Task RunAsync_NoSort_KeepsInputOrder()
    {
        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "rs", new FzfFilterSettings { Sort = false });

        Assert.AreEqual("src/main.rs\nsrc/sub/lib.rs\n", output);
    }

    [TestMethod]
    public async Task RunAsync_TiebreakIndex_KeepsInputOrderOnEqualScores()
    {
        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "rs", new FzfFilterSettings { Tiebreak = [FzfTiebreak.Index] });

        Assert.AreEqual("src/main.rs\nsrc/sub/lib.rs\n", output);
    }

    [TestMethod]
    public async Task RunAsync_Tac_StillRanksByScoreAndLength()
    {
        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "main", new FzfFilterSettings { Tac = true });

        Assert.AreEqual("Main.go\nsrc/main.rs\n", output);
    }

    [TestMethod]
    public async Task RunAsync_TacWithNoSort_ReversesInputOrder()
    {
        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "rs", new FzfFilterSettings { Sort = false, Tac = true });

        Assert.AreEqual("src/sub/lib.rs\nsrc/main.rs\n", output);
    }

    [TestMethod]
    public async Task RunAsync_TacWithTiebreakIndex_ReversesTheIndexTiebreak()
    {
        (int _, string output) = await FzfFilterRun.RunAsync("xy ab\nx ab   \n", "ab", new FzfFilterSettings { Tac = true, Tiebreak = [FzfTiebreak.Index] });

        Assert.AreEqual("x ab   \nxy ab\n", output);
    }

    [TestMethod]
    [DataRow(false, "src/main.rs\nsrc/sub/lib.rs\ndocs/readme.md\ndata.json\nMain.go\n")]
    [DataRow(true, "Main.go\ndata.json\ndocs/readme.md\nsrc/sub/lib.rs\nsrc/main.rs\n")]
    public async Task RunAsync_EmptyQuery_PrintsEveryCandidateInInputOrder(bool tac, string expected)
    {
        (int exitCode, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, string.Empty, new FzfFilterSettings { Tac = tac });

        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_EmptyInput_ExitsOne()
    {
        (int exitCode, string output) = await FzfFilterRun.RunAsync(string.Empty, string.Empty);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_Print0_EndsEachMatchWithNul()
    {
        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "main", new FzfFilterSettings { Print0 = true });

        Assert.AreEqual("Main.go@src/main.rs@", output);
    }

    [TestMethod]
    public async Task RunAsync_PrintQueryWithPrint0_PrintsTheQueryFirst()
    {
        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "main", new FzfFilterSettings { PrintQuery = true, Print0 = true });

        Assert.AreEqual("main@Main.go@src/main.rs@", output);
    }

    [TestMethod]
    public async Task RunAsync_PrintQueryWithoutMatch_PrintsTheQueryAndExitsOne()
    {
        (int exitCode, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "zzz", new FzfFilterSettings { PrintQuery = true });

        Assert.AreEqual("zzz\n", output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_NthWithDelimiter_MatchesOnlyThatField()
    {
        FzfQuerySettings querySettings = new() { Nth = [new FzfFieldRange(2, 2)], Delimiter = Slash };

        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "m", querySettings: querySettings);

        Assert.AreEqual("src/main.rs\ndocs/readme.md\n", output);
    }

    [TestMethod]
    public async Task RunAsync_WithNth_MatchesTheFieldsButPrintsTheWholeLine()
    {
        FzfFilterSettings settings = new() { WithNth = [new FzfFieldRange(2, null)], Delimiter = Slash };

        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "main", settings);

        Assert.AreEqual("src/main.rs\n", output);
    }

    [TestMethod]
    [DataRow("foo:", 0)]
    [DataRow("foo$", 1)]
    public async Task RunAsync_WithNth_KeepsTheLastFieldsDelimiter(string query, int expectedExitCode)
    {
        FzfFilterSettings settings = new() { WithNth = [new FzfFieldRange(1, 1)], Delimiter = FzfFieldDelimiter.FromOption(":") };

        (int exitCode, string _) = await FzfFilterRun.RunAsync("foo:bar\n", query, settings);

        Assert.AreEqual(expectedExitCode, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_WithNthEndingInBlanks_MatchesTheFieldsWithoutTheirTrailingWhiteSpace()
    {
        // fzf -f "'a\ " --with-nth=1 on "a b" and "ab" prints nothing, exit 1: fzf trims what the joined fields end with.
        FzfFilterSettings settings = new() { WithNth = [new FzfFieldRange(1, 1)] };

        (int exitCode, string output) = await FzfFilterRun.RunAsync("a b\nab\n", "'a\\ ", settings);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_WithNthEndingInIdeographicSpace_TrimsItAsWhiteSpace()
    {
        // fzf -f "'<U+3000>" --with-nth=1.. on "a<U+3000>b" and "a<U+3000>" prints only "a<U+3000>b".
        FzfFilterSettings settings = new() { WithNth = [new FzfFieldRange(1, null)] };

        (int _, string output) = await FzfFilterRun.RunAsync("a\u3000b\na\u3000\n", "'\u3000", settings);

        Assert.AreEqual("a\u3000b\n", output);
    }

    [TestMethod]
    [DataRow("a \u001b[41m \u001b[0m\n", "'a\\ \\ ", 0)]
    [DataRow("a \u001b[31m \u001b[0m\n", "'a\\ ", 1)]
    [DataRow("a  \u001b[41m\n", "'a\\ \\ ", 0)]
    [DataRow("a\u001b[48;5;1m \u001b[0m\n", "'a\\ ", 0)]
    [DataRow("a\u001b[38;5;41m \u001b[0m\n", "'a\\ ", 1)]
    [DataRow("a\u001b[41m \u001b[49m \n", "'a\\ \\ ", 1)]
    [DataRow("a\u001b[41m \u001b[49m \n", "'a\\ ", 0)]
    [DataRow("a\u001b[48;2;1;2;3m \u001b[m\n", "'a\\ ", 0)]
    [DataRow("a\u001b[48;2;1;2m \u001b[m\n", "'a\\ ", 1)]
    [DataRow("a\u001b[4:41m \u001b[m\n", "'a\\ ", 1)]
    [DataRow("a\u001b[41;0m \u001b[m\n", "'a\\ ", 1)]
    [DataRow("a\u001b[41;;m \u001b[m\n", "'a\\ ", 0)]
    [DataRow("a\u001b[41;xm \u001b[m\n", "'a\\ ", 1)]
    [DataRow("a\u001b[101m \u001b[m\n", "'a\\ ", 0)]
    [DataRow("a\u001b[48;5m \u001b[m\n", "'a\\ ", 1)]
    [DataRow("a\u001b[48;7m \u001b[m\n", "'a\\ ", 1)]
    [DataRow("a\u001b[41m\u001b[K \u001b[m\n", "'a\\ ", 0)]
    [DataRow("a\u001b[41m\u001b[2;4;7;48m \u001b[m\n", "'a\\ ", 1)]
    [DataRow("a\u001b[41m\u001b[39;59;30;90;48;5;3m \u001b[m\n", "'a\\ ", 0)]
    [DataRow("a\u001b[41m\u001b[48;2;9;9;9;49m \u001b[m\n", "'a\\ ", 1)]
    [DataRow("a\u001b[41m\u001b[38;2;9;9;9m \u001b[m\n", "'a\\ ", 0)]
    [DataRow("a\u001b[41m\u001b(B \u001b[m\n", "'a\\ ", 0)]
    [DataRow("a\u001b[41m\u001b[58;5;3m \u001b[m\n", "'a\\ ", 0)]
    [DataRow("a\u001b[41m\u001b[108;1m \u001b[m\n", "'a\\ ", 0)]
    [DataRow("a\u001b[41m\u001b[99999999999999999999m \u001b[m\n", "'a\\ ", 0)]
    [DataRow("a\u001b[41m\u001b[4:3;7m \u001b[m\n", "'a\\ ", 0)]
    public async Task RunAsync_AnsiWithNthEndingInBlanks_KeepsTheBlanksABackgroundColourCovers(string input, string query, int expectedExitCode)
    {
        // Measured with fzf -f <query> --with-nth=1.. --ansi: blanks under a background colour stay part of the match text.
        FzfFilterSettings settings = new() { Ansi = true, WithNth = [new FzfFieldRange(1, null)] };

        (int exitCode, string _) = await FzfFilterRun.RunAsync(input, query, settings);

        Assert.AreEqual(expectedExitCode, exitCode);
    }

    [TestMethod]
    [DataRow(1, 1)]
    [DataRow(2, 0)]
    public async Task RunAsync_AnsiWithNth_CarriesTheBackgroundColourOfEarlierFields(int field, int expectedExitCode)
    {
        // fzf -f "'a\ " --ansi --with-nth=2 on "<bg>x a <reset>" matches; --with-nth=1 on "a <bg>b<reset>" does not.
        FzfFilterSettings settings = new() { Ansi = true, WithNth = [new FzfFieldRange(field, field)] };
        string input = field == 2 ? "\u001b[41mx a \u001b[0m\n" : "a \u001b[41m \u001b[0m\n";

        (int exitCode, string _) = await FzfFilterRun.RunAsync(input, "'a\\ ", settings);

        Assert.AreEqual(expectedExitCode, exitCode);
    }

    [TestMethod]
    [DataRow("", 1, false, "")]
    [DataRow("", 2, false, "e f\n")]
    [DataRow("", 3, false, "c d\ne f\n")]
    [DataRow("", 10, false, "a b\nc d\ne f\n")]
    [DataRow("", 2, true, "e f\n")]
    [DataRow(" ", 2, false, "e f\n")]
    [DataRow("!zz", 2, false, "c d\ne f\n")]
    [DataRow("e", 1, false, "e f\n")]
    public async Task RunAsync_HeaderLinesAndTail_SkipsTheHeaderCountFromTheKeptRecordsOnlyForAnEmptyQuery(string query, int tail, bool tac, string expected)
    {
        // fzf -f <query> --header-lines=1 --tail=<tail> [--tac]: an empty query lists the kept records after as many as
        // there are header lines (fzf's PassMerger); any other query matches every kept record that is not a header.
        FzfFilterSettings settings = new() { HeaderLines = 1, Tail = tail, Tac = tac };

        (int exitCode, string output) = await FzfFilterRun.RunAsync("h1\na b\nc d\ne f\n", query, settings);

        Assert.AreEqual(expected, output);
        Assert.AreEqual(expected.Length > 0 ? 0 : 1, exitCode);
    }

    [TestMethod]
    [DataRow("", "e f\n")]
    [DataRow(" ", "c d\ne f\n")]
    public async Task RunAsync_NoExtendedHeaderLinesAndTail_TreatsOnlyAnEmptyQueryAsEmpty(string query, string expected)
    {
        // fzf -f <query> --header-lines=1 --tail=2 --no-extended: a lone blank is a term there, so it matches.
        FzfFilterSettings settings = new() { HeaderLines = 1, Tail = 2 };

        (int _, string output) = await FzfFilterRun.RunAsync("h1\na b\nc d\ne f\n", query, settings, new FzfQuerySettings { Extended = false });

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public async Task RunAsync_EmptyQueryHeaderLinesAndTail_ListsNothingAndExitsOne()
    {
        // fzf -f '' --header-lines=1 --tail=1 on h1, "a b", "c d", "e f" prints nothing, exit 1.
        FzfFilterSettings settings = new() { HeaderLines = 1, Tail = 1 };

        (int exitCode, string output) = await FzfFilterRun.RunAsync("h1\na b\nc d\ne f\n", string.Empty, settings);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_AcceptNth_PrintsOnlyTheFieldsWithoutTheLastDelimiter()
    {
        FzfFilterSettings settings = new() { AcceptNth = [new FzfFieldRange(1, 1)], Delimiter = Slash };

        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "main", settings);

        Assert.AreEqual("Main.go\nsrc\n", output);
    }

    [TestMethod]
    [DataRow(1, 2, "Main.go\nsrc/main.rs\n")]
    [DataRow(2, 1, "Main.go\nmain.rssrc\n")]
    public async Task RunAsync_AcceptNthOfTwoFields_JoinsThemAsTheyAre(int first, int second, string expected)
    {
        FzfFilterSettings settings = new() { AcceptNth = [new FzfFieldRange(first, first), new FzfFieldRange(second, second)], Delimiter = Slash };

        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "main", settings);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public async Task RunAsync_AcceptNthWithAwkFields_TrimsTheLastFieldsBlanks()
    {
        FzfFilterSettings settings = new() { AcceptNth = [new FzfFieldRange(3, 3), new FzfFieldRange(1, 1)] };

        (int _, string output) = await FzfFilterRun.RunAsync("  a b  c  \n", "a", settings);

        Assert.AreEqual("c  a\n", output);
    }

    [TestMethod]
    public async Task RunAsync_HeaderLines_SkipsTheFirstLines()
    {
        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "main", new FzfFilterSettings { HeaderLines = 1 });

        Assert.AreEqual("Main.go\n", output);
    }

    [TestMethod]
    [DataRow(1, 0)]
    [DataRow(2, 1)]
    public async Task RunAsync_Tail_KeepsOnlyTheLastCandidatesAfterTheHeader(int tail, int headerLines)
    {
        (int _, string output) = await FzfFilterRun.RunAsync(FzfFilterRun.TableInput, "main", new FzfFilterSettings { Tail = tail, HeaderLines = headerLines });

        Assert.AreEqual("Main.go\n", output);
    }

    [TestMethod]
    [DataRow(false, "\u001b[31mred\u001b[0m apple\n")]
    [DataRow(true, "red apple\n")]
    public async Task RunAsync_Ansi_StripsColourCodesFromThePrintedLine(bool ansi, string expected)
    {
        (int _, string output) = await FzfFilterRun.RunAsync("x\n\u001b[31mred\u001b[0m apple\n", "red", new FzfFilterSettings { Ansi = ansi });

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public async Task RunAsync_AnsiWithWithNth_MatchesTheFieldWithoutColourCodes()
    {
        FzfFilterSettings settings = new() { Ansi = true, WithNth = [new FzfFieldRange(1, 1)] };

        (int exitCode, string _) = await FzfFilterRun.RunAsync("\u001b[31mred\u001b[0m apple\n", "^red$", settings);

        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_Read0_SplitsAtNulAndKeepsNewlines()
    {
        (int _, string output) = await FzfFilterRun.RunAsync("ab\nab\n", string.Empty, new FzfFilterSettings { Read0 = true });

        Assert.AreEqual("ab\nab\n\n", output);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task RunAsync_EmptyLineAndCarriageReturnsOnWindows_DropsOnlyTheCarriageReturnBeforeANewline()
    {
        (int _, string output) = await FzfFilterRun.RunAsync("a\n\nx\r\na\rb\r", string.Empty);

        Assert.AreEqual("a\n\nx\na\rb\r\n", output);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task RunAsync_EmptyLineAndCarriageReturnsOffWindows_KeepsEveryCarriageReturn()
    {
        (int _, string output) = await FzfFilterRun.RunAsync("a\n\nx\r\na\rb\r", string.Empty);

        Assert.AreEqual("a\n\nx\r\na\rb\r\n", output);
    }

    [TestMethod]
    public async Task RunAsync_AcceptNthEndingInAnEmptyField_DropsTheDelimiterBeforeIt()
    {
        FzfFilterSettings settings = new() { AcceptNth = [new FzfFieldRange(2, 2), new FzfFieldRange(3, 3)], Delimiter = Slash };

        (int _, string output) = await FzfFilterRun.RunAsync("a/b/\n", "a", settings);

        Assert.AreEqual("b\n", output);
    }

    [TestMethod]
    [DataRow("", 0, 1, false, false, "h1\na b\nc d\ne f\n")]
    [DataRow("", 0, 1, true, false, "e f\n")]
    [DataRow("", 0, 1, false, true, "e f\n")]
    [DataRow("", 0, 2, true, false, "e f\nc d\n")]
    [DataRow("", 1, 2, false, false, "a b\nc d\ne f\n")]
    [DataRow("", 1, 2, true, false, "e f\n")]
    [DataRow("", 1, 2, false, true, "e f\n")]
    [DataRow("a", 0, 1, false, false, "a b\n")]
    [DataRow("a", 0, 1, true, false, "")]
    [DataRow("a", 0, 1, false, true, "")]
    public async Task RunAsync_NoSortAndTail_AppliesTheTailOnlyWithTacOrSync(string query, int headerLines, int tail, bool tac, bool sync, string expected)
    {
        // fzf -f <query> --no-sort --header-lines=<n> --tail=<n> [--tac] [--sync], measured on 2026-12-22.
        FzfFilterSettings settings = new() { Sort = false, HeaderLines = headerLines, Tail = tail, Tac = tac, Sync = sync };

        (int exitCode, string output) = await FzfFilterRun.RunAsync("h1\na b\nc d\ne f\n", query, settings);

        Assert.AreEqual(expected, output);
        Assert.AreEqual(expected.Length > 0 ? 0 : 1, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_SortedWithSync_StillAppliesTheTail()
    {
        // fzf -f a --tail=1 --sync prints nothing, exit 1.
        (int exitCode, string output) = await FzfFilterRun.RunAsync("h1\na b\nc d\ne f\n", "a", new FzfFilterSettings { Tail = 1, Sync = true });

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow("\u001b[41mx\n1a \n2a\u001b[m \n3a \n", "1a \n")]
    [DataRow("x\u001b[41m\n1a \n", "1a \n")]
    [DataRow("\u001b[41mx\n1a b\n2a b\n3a b\n4a b\n5a b\n", "2a b\n4a b\n")]
    [DataRow("\u001b[41mx y\n1a b\n2a b\n3a b\n4a b\n5a b\n", "2a b\n4a b\n")]
    public async Task RunAsync_AnsiWithNthAndABackgroundColourLeftOpen_KeepsTheTrailingBlanksOfLaterLines(string input, string expected)
    {
        // fzf -f "'a\ " --ansi --with-nth=1, measured on 2026-12-22: a line of one field goes on from the line before; the
        // first field of a longer line goes on from the line before that one, so the colour comes back on every other line.
        FzfFilterSettings settings = new() { Ansi = true, WithNth = [new FzfFieldRange(1, 1)] };

        (int exitCode, string output) = await FzfFilterRun.RunAsync(input, "'a\\ ", settings);

        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(1, null, "2a b\n4a b\n")]
    [DataRow(0, 3, "4a b\n")]
    public async Task RunAsync_AnsiWithNthAndABackgroundColourLeftOpenOnALineNotListed_StillCarriesIt(int headerLines, int? tail, string expected)
    {
        // The same with --header-lines=1 or --tail=3: header lines and the lines --tail drops carry their colour on too.
        FzfFilterSettings settings = new() { Ansi = true, WithNth = [new FzfFieldRange(1, 1)], HeaderLines = headerLines, Tail = tail };

        (int exitCode, string output) = await FzfFilterRun.RunAsync("\u001b[41mx y\n1a b\n2a b\n3a b\n4a b\n5a b\n", "'a\\ ", settings);

        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_AnsiWithNthTemplateAndABackgroundColourLeftOpen_CarriesItIntoTheTemplatesOwnText()
    {
        // fzf -f "'a\ " --ansi --with-nth='{1} ' prints only 1a: the open background covers the blank the template itself ends with.
        FzfFilterSettings settings = new() { Ansi = true, WithNthTemplate = FzfFieldTemplate.Parse("{1} ") };

        (int _, string output) = await FzfFilterRun.RunAsync("\u001b[41mx\n1a\n2a\u001b[m\n3a\n", "'a\\ ", settings);

        Assert.AreEqual("1a\n", output);
    }

    [TestMethod]
    [DataRow("x", null)]
    [DataRow("", null)]
    [DataRow("!x", null)]
    [DataRow("x", 1)]
    [DataRow("zzz", null)]
    public async Task RunAsync_WithoutSortingInPiecesOfAnySize_PrintsWhatItPrintsForTheWholeInput(string query, int? tail)
    {
        const string Input = "x1 a\ny\n\nx2 日本 b\nx3 c\nz\nx4 d";
        FzfFilterSettings settings = new() { Sort = false, HeaderLines = 2, Tail = tail, AcceptNthTemplate = FzfFieldTemplate.Parse("{n}:{1}") };
        (int, string) whole = await FzfFilterRun.RunAsync(Input, query, settings);

        for (int size = 1; size < 12; size++)
        {
            Assert.AreEqual(whole, await FzfFilterRun.RunAsync(Input, query, settings, pieceSize: size), $"pieces of {size} bytes");
        }
    }

    [TestMethod]
    public async Task RunAsync_WithoutSortingInPieces_SkipsHeaderLinesAndCountsThemInTheIndex()
    {
        // printf "x1 a\ny\nx2 b\nx3 c" | fzf -f x --no-sort --header-lines=2 --accept-nth="{n}:{1}"
        FzfFilterSettings settings = new() { Sort = false, HeaderLines = 2, AcceptNthTemplate = FzfFieldTemplate.Parse("{n}:{1}") };

        (int exitCode, string output) = await FzfFilterRun.RunAsync("x1 a\ny\nx2 b\nx3 c", "x", settings, pieceSize: 3);

        Assert.AreEqual("2:x2\n3:x3\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_WithoutSortingInPieces_CarriesAColourLeftOpenIntoTheNextPiece()
    {
        FzfFilterSettings settings = new() { Sort = false, Ansi = true, WithNth = [new FzfFieldRange(1, 1)] };

        (int _, string output) = await FzfFilterRun.RunAsync("\u001b[41mx y\n1a b\n2a b\n3a b\n4a b\n5a b\n", "'a\\ ", settings, pieceSize: 4);

        Assert.AreEqual("2a b\n4a b\n", output);
    }

    [TestMethod]
    [DataRow(true, "x\n")]
    [DataRow(false, "x\r\n")]
    public void Take_ACarriageReturnInThePieceBeforeItsNewline_IsDroppedOnWindows(bool onWindows, string expected)
    {
        FzfFilterSettings settings = new() { Sort = false };
        FzfStreamingFilter filter = new(FzfQuery.Parse("x", new FzfQuerySettings()), settings, onWindows);

        Assert.IsEmpty(filter.Take("x\r"u8, CancellationToken.None));
        FzfFilterItem match = filter.Take("\ny"u8, CancellationToken.None).Single();

        Assert.AreEqual(expected, match.MatchText + "\n");
        Assert.IsEmpty(filter.TakeLast(CancellationToken.None));
    }

    [TestMethod]
    public void Take_Cancelled_StopsMatching()
    {
        FzfStreamingFilter filter = new(FzfQuery.Parse("x", new FzfQuerySettings()), new FzfFilterSettings { Sort = false }, onWindows: false);

        Assert.ThrowsExactly<OperationCanceledException>(() => filter.Take("x\n"u8, new CancellationToken(canceled: true)));
    }
}
