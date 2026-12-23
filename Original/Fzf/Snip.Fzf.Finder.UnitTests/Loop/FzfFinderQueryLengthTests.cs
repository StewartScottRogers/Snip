using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// fzf cuts the query to 1,000 runes after each round of actions. Measured with the pinned fzf 0.76.0 on 2026-12-22 (Linux,
/// under <c>script</c>, 10 rows by 40 columns, input <c>cherry</c> and <c>apple</c>), such as
/// <c>fzf --print-query --disabled --bind 'ctrl-x:put(LONG)'</c>, where LONG is 1,000 times <c>a</c> and a <c>b</c>, then
/// Ctrl-X and Enter: the query printed is 1,000 times <c>a</c>. Every expected value here was printed by fzf.
/// </summary>
[TestClass]
public sealed class FzfFinderQueryLengthTests
{
    private const string PutLong = "ctrl-x:put({LONG})";

    private static readonly string[] Lines = ["cherry", "apple"];
    private static readonly string Most = new('a', 1000);
    private static readonly string TooLong = Most + "b";

    [TestMethod]
    public async Task RunAsync_ARoundLeaving1001Runes_KeepsTheFirst1000() =>
        Assert.AreEqual(Most, await QueryPrintedAsync([$"--bind={PutLong}"], Keys.Ctrl('x'), Keys.Enter));

    [TestMethod]
    public async Task RunAsync_ARoundLeaving1001Runes_KeepsTheCursorWithinThem() =>
        Assert.AreEqual(Most[1..], await QueryPrintedAsync([$"--bind={PutLong}"], Keys.Ctrl('x'), Keys.Backspace, Keys.Enter));

    [TestMethod]
    public async Task RunAsync_ACursorBeforeTheCut_StaysWhereItIs() =>
        Assert.AreEqual("Q" + Most[1..], await QueryPrintedAsync([$"--bind={PutLong}+beginning-of-line"], Keys.Ctrl('x'), Keys.Of('Q'), Keys.Enter));

    // Measured with 1,000 times \u00e9, which fzf counts as runes, not bytes; an emoji is one rune too.
    [TestMethod]
    public async Task RunAsync_CharactersOfTwoUtf16Units_CountOnce()
    {
        string wide = string.Concat(Enumerable.Repeat("\U0001F600", 1000));

        Assert.AreEqual(wide, await QueryPrintedAsync([$"--bind=ctrl-x:put({wide}b)"], Keys.Ctrl('x'), Keys.Enter));
    }

    // The cut comes after the round, not after each action.
    [TestMethod]
    public async Task RunAsync_BackspaceInTheSameRound_DeletesBeforeTheCut() =>
        Assert.AreEqual(Most, await QueryPrintedAsync([$"--bind={PutLong}+backward-delete-char"], Keys.Ctrl('x'), Keys.Enter));

    [TestMethod]
    [DataRow("accept", "\ncherry\n")]
    [DataRow("print-query", "\n")]
    public async Task RunAsync_ARoundThatEndsTheFinder_PrintsTheCutQuery(string ending, string printedAfter) =>
        Assert.AreEqual(Most + printedAfter, await OutputAsync([$"--bind={PutLong}+{ending}"], Keys.Ctrl('x')));

    [TestMethod]
    public async Task RunAsync_ALongQueryOption_IsCutByTheFirstRoundAndRaisesChange() =>
        Assert.AreEqual(Most + "\nchanged\ncherry\n", await OutputAsync([$"--query={TooLong}", "--bind=change:print(changed)"], Keys.Ctrl('a'), Keys.Enter));

    [TestMethod]
    public async Task RunAsync_TypingAtTheLimit_RaisesNoChange() =>
        Assert.AreEqual(Most + "\ncherry\n", await OutputAsync([$"--query={Most}", "--bind=change:print(changed)"], Keys.Of('z'), Keys.Enter));

    [TestMethod]
    public async Task RunAsync_AnExpectedKey_PrintsALongQueryOptionWhole() =>
        Assert.AreEqual(TooLong + "\nctrl-t\ncherry\n", await OutputAsync([$"--query={TooLong}", "--expect=ctrl-t"], Keys.Ctrl('t')));

    [TestMethod]
    public async Task RunAsync_AHiddenInput_KeepsALongQueryOption() =>
        Assert.AreEqual(TooLong, await QueryPrintedAsync([$"--query={TooLong}", "--no-input"], Keys.Ctrl('x'), Keys.Enter));

    // fzf cuts after each pasted character: the Backspace deletes the 1,000th rune, not the 1,001st.
    [TestMethod]
    [DataRow("", 1000)]
    [DataRow("\u007f", 999)]
    public async Task RunAsync_ALongPaste_IsCutAfterEachCharacter(string pastedAfter, int expectedLength) =>
        Assert.AreEqual(Most[..expectedLength], await QueryPrintedAsync([], new FzfPasteEvent(TooLong + pastedAfter), Keys.Enter));

    [TestMethod]
    public async Task RunAsync_SearchAfterALongPut_StillSearchesItsOwnText()
    {
        FinderRun run = FinderRun.Of(Lines, "--print-query", $"--bind=ctrl-x:put({TooLong})+search(ch)");
        await run.SeesAsync("2/2");

        run.Press(Keys.Ctrl('x'));
        await run.SeesAsync("1/2", "cherry");
        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual(Most + "\ncherry\n", run.Output);
    }

    private static async Task<string> QueryPrintedAsync(string[] arguments, params FzfTerminalEvent[] events)
    {
        string output = await OutputAsync(arguments, events);
        StringAssert.EndsWith(output, "\ncherry\n");
        return output[..^"\ncherry\n".Length];
    }

    private static async Task<string> OutputAsync(string[] arguments, params FzfTerminalEvent[] events)
    {
        FinderRun run = FinderRun.Of(Lines, ["--print-query", "--disabled", .. arguments.Select(argument => argument.Replace("{LONG}", TooLong))]);
        await run.SeesAsync("cherry", "apple");
        run.Terminal.Script.Enqueue(events);
        Assert.AreEqual(0, await run.EndsAsync());
        return run.Output;
    }
}
