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
    public async Task RunAsync_EmptyLineAndCarriageReturns_AreCandidatesAsFzfReadsThem()
    {
        (int _, string output) = await FzfFilterRun.RunAsync("a\n\nx\r\na\rb\r", string.Empty);

        Assert.AreEqual("a\n\nx\na\rb\r\n", output);
    }

    [TestMethod]
    public async Task RunAsync_AcceptNthEndingInAnEmptyField_DropsTheDelimiterBeforeIt()
    {
        FzfFilterSettings settings = new() { AcceptNth = [new FzfFieldRange(2, 2), new FzfFieldRange(3, 3)], Delimiter = Slash };

        (int _, string output) = await FzfFilterRun.RunAsync("a/b/\n", "a", settings);

        Assert.AreEqual("b\n", output);
    }
}
