using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.History;

/// <summary>Every outcome was measured with fzf 0.76.0 on a pseudo-terminal (WSL, 2026-12-21).</summary>
[TestClass]
public sealed class FzfHistoryPartTests
{
    private readonly MemoryHistoryFiles files = new();

    [TestMethod]
    public void CreateParts_TheFinderItself_HasTheHistory() =>
        Assert.IsTrue(FzfFinderPartAttribute.CreateParts(typeof(FzfHistoryPart).Assembly).OfType<FzfHistoryPart>().Any());

    [TestMethod]
    public async Task RunAsync_CtrlPAndCtrlN_WalkTheHistoryAndKeepTheTypedQuery()
    {
        files["h"] = "o\te\ntwo\n";
        FinderRun run = Start("--history=h");
        run.Type("t");
        await run.SeesAsync("> t", "1/3");

        run.Press(Keys.Ctrl('p'));
        await run.SeesAsync("> two");
        run.Press(Keys.Ctrl('p'));
        await run.SeesAsync("> o e");

        // Both queries match one item, so only the row under the cursor tells whose results are shown.
        await run.SeesCurrentAsync("one");
        run.Press(Keys.Ctrl('n'), Keys.Ctrl('n'), Keys.Ctrl('n'));
        await run.SeesAsync("> t ");
        await run.SeesCurrentAsync("two");

        run.Press(Keys.Enter);
        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("two\n", run.Output);
        Assert.AreEqual("o\te\ntwo\nt\n", files["h"]);
    }

    [TestMethod]
    public async Task RunAsync_NothingMatched_AddsTheQuery()
    {
        FinderRun run = Start("--history=h");
        await run.SeesAsync("3/3");
        run.Type("q");
        await run.SeesAsync("0/3");

        run.Press(Keys.Enter);

        Assert.AreEqual(1, await run.EndsAsync());
        Assert.AreEqual("q\n", files["h"]);
    }

    [TestMethod]
    public async Task RunAsync_Aborted_AddsNothing()
    {
        FinderRun run = Start("--history=h", "--query=q");
        await run.SeesAsync("0/3");

        run.Press(Keys.Escape);

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.AreEqual(string.Empty, files["h"]);
    }

    [TestMethod]
    [DataRow("--select-1", "one", 0)]
    [DataRow("--exit-0", "zz", 1)]
    public async Task RunAsync_SettledBeforeItIsShown_AddsNothing(string option, string query, int exitCode)
    {
        FinderRun run = Start("--history=h", option, "--query", query);

        Assert.AreEqual(exitCode, await run.EndsAsync());
        Assert.AreEqual(string.Empty, files["h"]);
    }

    [TestMethod]
    public async Task RunAsync_EndedByACommandSuchAsBecome_AddsTheQueryOnceBeforeItRuns()
    {
        string seenByCommand = string.Empty;
        RecordingPart part = new();
        part.OnF5 = _ =>
        {
            part.Session.Ending.RequestEnd(_ =>
            {
                seenByCommand = files["h"];
                return ValueTask.FromResult(5);
            });
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([new FzfHistoryPart(files), part], ["one"], ["--history=h", "--query=o"]);
        await run.SeesAsync("1/1");

        run.Press(new FzfKeyEvent(FzfKey.F5, FzfKeyModifiers.None, null, []));

        Assert.AreEqual(5, await run.EndsAsync());
        Assert.AreEqual("o\n", seenByCommand);
        Assert.AreEqual("o\n", files["h"]);
    }

    [TestMethod]
    public async Task RunAsync_WithoutHistory_TheActionsLeaveTheQuery()
    {
        FinderRun run = Start("--bind=f1:previous-history,f2:next-history", "--query=t");
        await run.SeesAsync("> t", "1/3");

        run.Press(new FzfKeyEvent(FzfKey.F1, FzfKeyModifiers.None, null, []), new FzfKeyEvent(FzfKey.F2, FzfKeyModifiers.None, null, []), Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("two\n", run.Output);
        Assert.AreEqual(0, files.Writes);
    }

    [TestMethod]
    public async Task RunAsync_AHistoryThatCannotBeOpened_FailsBeforeTheTerminalIsTaken()
    {
        files.Unwritable.Add("h");
        FinderRun run = Start("--history=h");

        FzfHistoryException error = await Assert.ThrowsExactlyAsync<FzfHistoryException>(run.EndsAsync);

        Assert.AreEqual("permission denied: h", error.Message);
        CollectionAssert.AreEqual(Enumerable.Repeat(string.Empty, 10).ToArray(), run.Rows());
    }

    private FinderRun Start(params string[] arguments) => FinderRun.With([new FzfHistoryPart(files)], ["one", "two", "xyz"], arguments);
}
