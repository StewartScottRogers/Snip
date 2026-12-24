using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Finder.Execution;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// What the finder does with results that come after a newer search or a reload was asked for (ADR-0325). The searches are held, so each test
/// fixes the order of the results and the keys. fzf 0.76.0 runs what <c>wait</c> holds back on whichever final results come first: typing
/// <c>s</c> and pressing the key of <c>change-query(lib)+wait+accept</c> at once gave <c>src/main.rs</c> twice in 600 runs and
/// <c>src/lib.rs</c> in the others (Linux, <c>script</c>, 2026-12-23).
/// </summary>
[TestClass]
public sealed class FzfFinderLateResultTests
{
    private static readonly string[] Files = ["src/main.rs", "src/lib.rs", "README.md", "src/map.rs"];

    private readonly RecordingPart part = new();
    private readonly CommandScript commands = new();
    private readonly HeldSearches searches = new();

    [TestMethod]
    [DataRow("m", "change-query(lib)+wait+accept", "src/lib.rs")]
    [DataRow("lib", "change-query()+wait+last+accept", "src/map.rs")]
    [DataRow("m", "search(lib)+wait+accept", "src/lib.rs")]
    [DataRow("a", "toggle-sort+wait+accept", "src/main.rs")]
    [DataRow("s", "exclude+wait+last+accept", "src/map.rs")]
    [DataRow("m", "change-nth(1)+wait+accept", "README.md")]
    [DataRow("s", "disable-search+wait+accept", "src/lib.rs")]
    [DataRow("s", "disable-search+change-query(zzz)+wait+accept", "src/lib.rs")]
    [DataRow("m", "toggle-search+change-query(lib)+toggle-search+wait+accept", "src/lib.rs")]
    public async Task RunAsync_AnOldResultAfterTheKeyThatWaits_RunsTheRestOnTheNewResults(string typed, string actions, string expected)
    {
        FinderRun run = await StartAsync("--delimiter=/", $"--bind=ctrl-x:{actions}");

        PressBehindALateResult(run, typed, Keys.Ctrl('x'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual(expected + "\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_AnOldResultBeforeAQueryTheMatcherStillHasResultsFor_RunsTheRestOnThose()
    {
        FinderRun run = await StartAsync("--bind=ctrl-x:change-query(m)+wait+last+accept");
        run.Press(Keys.Of('m'));
        await run.SeesAsync("3/4");

        PressBehindALateResult(run, "a", Keys.Ctrl('x'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("README.md\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_TwoQueryChangesWithAWaitAfterEach_ActOnTheResultsOfEach()
    {
        FinderRun run = await StartAsync("--multi", "--bind=ctrl-x:change-query(lib)+wait+toggle+change-query(README)+wait+toggle+accept");

        PressBehindALateResult(run, "s", Keys.Ctrl('x'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/lib.rs\nREADME.md\n", run.Output);
    }

    // As in fzf 0.76.0 (Linux, script, 2026-12-23): the old items hold the tracked one, but only the complete new list is searched for it.
    [TestMethod]
    public async Task RunAsync_AQueryChangeWithATrackedReloadSync_FindsTheItemInTheNewList()
    {
        FinderRun run = await StartAsync("--track", "--id-nth=..", "--no-sort", "--bind=ctrl-x:change-query(main)+reload-sync(list)");
        commands.OnRun = (_, _) => CommandScript.Printing("main1", "main2", "src/main.rs");

        PressBehindALateResult(run, "m", Keys.Ctrl('x'));

        await run.SeesAsync("3/3", "main1");
        await run.SeesCurrentAsync("src/main.rs");
    }

    [TestMethod]
    [DataRow("toggle-search")]
    [DataRow("enable-search")]
    public async Task RunAsync_AnOldResultOfAPausedSearch_DoesNotEndTheWaitForTheSearchThatFollows(string action)
    {
        FinderRun run = await StartAsync("--disabled", $"--bind=ctrl-x:{action}+wait+accept");

        PressBehindALateResult(run, "lib", Keys.Ctrl('x'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/lib.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_WaitWhileSearchingIsPaused_StillEnds()
    {
        FinderRun run = await StartAsync("--disabled", "--bind=ctrl-x:change-query(lib)+wait+last+accept");

        PressBehindALateResult(run, "m", Keys.Ctrl('x'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/map.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_AnOldResultDuringTheRoundThatWaits_RunsTheRestOnTheNewResults()
    {
        commands.OnRun = (_, _) =>
        {
            searches.Finish();
            return CommandScript.Printing();
        };
        FinderRun run = await StartAsync("--bind=ctrl-x:change-query(lib)+execute-silent(x)+wait+accept");
        part.OnF5 = async cancellationToken =>
        {
            searches.Hold();
            await PressAsync(Keys.Of('m'), cancellationToken);
            await PressAsync(Keys.Ctrl('x'), cancellationToken);
            searches.Release();
        };

        run.Press(Keys.F5);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/lib.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_ASearchTheKeyCancels_LeavesTheWaitToTheNewOne()
    {
        FinderRun run = await StartAsync("--bind=ctrl-x:change-query(lib)+wait+accept");
        part.OnF5 = async cancellationToken =>
        {
            searches.Hold();
            await PressAsync(Keys.Of('m'), cancellationToken);
            searches.RunStep();
            await PressAsync(Keys.Ctrl('x'), cancellationToken);
            searches.Release();
        };

        run.Press(Keys.F5);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/lib.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_KeysDuringTheWait_AreDropped()
    {
        FinderRun run = await StartAsync("--print-query", "--bind=ctrl-x:change-query(lib)+wait+accept");

        PressBehindALateResult(run, "m", Keys.Ctrl('x'), Keys.Of('z'), Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("lib\nsrc/lib.rs\n", run.Output);
    }

    [TestMethod]
    [DataRow("abort")]
    [DataRow("cancel")]
    public async Task RunAsync_AbortDuringTheWait_DiscardsTheRestAndKeepsTheFinder(string action)
    {
        FinderRun run = await StartAsync($"--bind=ctrl-x:change-query(lib)+wait+print(held)+accept,ctrl-y:{action}");

        PressBehindALateResult(run, "m", Keys.Ctrl('x'), Keys.Ctrl('y'));
        await run.SeesAsync("1/4", "> lib");
        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/lib.rs\n", run.Output);
    }

    [TestMethod]
    [DataRow("become")]
    [DataRow("execute-silent")]
    [DataRow("execute")]
    public async Task RunAsync_ACommandAfterTheWait_GetsTheNewItem(string action)
    {
        FinderRun run = await StartAsync($"--bind=ctrl-x:change-query(lib)+wait+{action}(echo {{}})+accept");

        PressBehindALateResult(run, "m", Keys.Ctrl('x'));

        Assert.AreEqual(0, await run.EndsAsync());
        StringAssert.Contains(commands.Commands.Single(), "src/lib.rs");
    }

    // As in fzf 0.76.0 (Linux, script, 2026-12-23), which searches a changed query even when search(...) had searched the same text.
    [TestMethod]
    [DataRow("search(lib)", "change-query(lib)+wait+accept")]
    [DataRow("search(map)", "search(lib)+wait+accept")]
    [DataRow("search(map)", "transform-search(x)+wait+accept")]
    public async Task RunAsync_WaitAfterAnActionThatSearchesATextOfItsOwn_RunsTheRestOnItsResults(string first, string second)
    {
        commands.OnRun = (_, _) => CommandScript.Printing("lib");
        FinderRun run = await StartAsync($"--bind=ctrl-o:{first},ctrl-x:{second}");
        run.Press(Keys.Ctrl('o'));
        await run.SeesAsync("1/4");

        run.Press(Keys.Ctrl('x'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/lib.rs\n", run.Output);
    }

    [TestMethod]
    [DataRow("reload")]
    [DataRow("reload-sync")]
    public async Task RunAsync_AnOldResultAfterAReload_DoesNotEndTheWaitForItsItems(string action)
    {
        commands.OnRun = (_, _) => CommandScript.Printing("news");
        FinderRun run = await StartAsync($"--bind=ctrl-x:{action}(list)+wait+accept");
        part.OnF5 = async cancellationToken =>
        {
            await SearchWithoutEndAsync('s', cancellationToken);
            await PressAsync(Keys.Ctrl('x'), cancellationToken);
        };

        run.Press(Keys.F5);

        // The search of the new items has been asked for, behind the old one.
        await UntilAsync(() => commands.Ended.Count == 1 && !part.Session.Candidates.IsReading);
        searches.Release();
        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("news\n", run.Output);
    }

    // fzf 0.76.0 takes the old list's item for the one it waits for, and the cursor goes to the first new item (3,000,000 items, one run).
    [TestMethod]
    public async Task RunAsync_AnOldResultDuringATrackedReload_LeavesTheCursorToFindItsItemInTheNewList()
    {
        TaskCompletionSource<FzfProcessResult> listing = new(TaskCreationOptions.RunContinuationsAsynchronously);
        commands.OnRun = (_, _) => listing.Task;
        FinderRun run = await StartAsync("--track", "--id-nth=..", "--no-sort", "--bind=ctrl-x:reload(list)");
        part.OnF5 = async cancellationToken =>
        {
            await SearchWithoutEndAsync('m', cancellationToken);
            await PressAsync(Keys.Ctrl('x'), cancellationToken);
            searches.Release();
        };
        run.Press(Keys.F5);
        await run.Terminal.WhenReadAsync(1);
        await run.SeesAsync("3/4");

        listing.SetResult(FzfProcessResult.Exited(0, "m1\nm2\nsrc/main.rs\n"));

        await run.SeesAsync("3/3", "m1");
        await run.SeesCurrentAsync("src/main.rs");
    }

    [TestMethod]
    public async Task RunAsync_AnOldResultBeforeANewWithNth_LeavesTheMarksToTheNewResults()
    {
        FinderRun run = await StartAsync("--multi", "--delimiter=/", "--with-nth=1..", "--bind=ctrl-x:change-query(ma)+change-with-nth(2)+wait+accept");
        run.Press(Keys.Tab);
        await run.SeesAsync("(1)");
        part.OnF5 = async cancellationToken =>
        {
            searches.Hold();
            part.Session.Services.Get<IFzfItemExclusion>().Exclude([2]);
            await PressAsync(Keys.Of('b'), cancellationToken);
            searches.Finish();
            await PressAsync(Keys.Ctrl('x'), cancellationToken);
            searches.Release();
        };

        run.Press(Keys.F5);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/main.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_APartialResultAfterReadingEnded_RaisesOnlyResult()
    {
        ScriptedCandidates candidates = new ScriptedCandidates().Send("one");
        FinderRun run = StartReading(candidates, "--query=o", "--bind=load:print(load),zero:print(zero),one:print(one),result:print(result),result-final:print(final)+accept");
        await ReadTheRestBehindAPartialSearchAsync(candidates, "two");

        searches.Release();

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("result\nload\nresult\nfinal\none\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_APartialResultAfterReadingEnded_DoesNotEndTheWaitForEveryItem()
    {
        ScriptedCandidates candidates = new ScriptedCandidates().Send("one");
        FinderRun run = StartReading(candidates, "--query=o", "--bind=start:wait+last+accept");
        await ReadTheRestBehindAPartialSearchAsync(candidates, "two");

        searches.Release();

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("two\n", run.Output);
    }

    [TestMethod]
    [DataRow("--select-1", "o", "one", "two", "2/2")]
    [DataRow("--exit-0", "two", "one", "two", "1/2")]
    [DataRow("--sync", "two", "one", "two", "1/2")]
    public async Task RunAsync_APartialResultBeforeTheFinderShows_SettlesNothing(string option, string query, string first, string second, string counter)
    {
        ScriptedCandidates candidates = new ScriptedCandidates().Send(first);
        searches.Hold();
        FinderRun run = FinderRun.With([part], candidates, [option, "--query=" + query], commands, searches);
        await ReadTheRestBehindAPartialSearchAsync(candidates, second);

        searches.Release();

        await run.SeesAsync(counter);
    }

    [TestMethod]
    public async Task RunAsync_WaitOnAnEmptyList_Ends()
    {
        FinderRun run = FinderRun.With([part], new ScriptedCandidates().End(), ["--bind=ctrl-x:change-query(lib)+wait+abort"], commands, searches);
        await run.SeesAsync("0/0");

        PressBehindALateResult(run, "m", Keys.Ctrl('x'));

        Assert.AreEqual(130, await run.EndsAsync());
    }

    [TestMethod]
    public async Task RunAsync_WaitWhileCandidatesAreRead_EndsWithTheResultsOfAllOfThem()
    {
        ScriptedCandidates candidates = new ScriptedCandidates().Send(Files);
        FinderRun run = FinderRun.With([part], candidates, ["--bind=ctrl-x:change-query(lib)+wait+last+accept"], commands, searches);
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(20));
        await run.SeesAsync("4/4");
        PressBehindALateResult(run, "m", Keys.Ctrl('x'));
        await run.SeesAsync("1/4", "> lib");

        candidates.Send("src/library.rs").End();

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/library.rs\n", run.Output);
    }

    private async Task<FinderRun> StartAsync(params string[] arguments)
    {
        FinderRun run = FinderRun.With([part, new FzfExecutionPart()], new ScriptedCandidates().Send(Files).End(), arguments, commands, searches);
        await run.SeesAsync("4/4");
        return run;
    }

    private FinderRun StartReading(ScriptedCandidates candidates, params string[] arguments)
    {
        searches.Hold();
        return FinderRun.With([part], candidates, arguments, commands, searches);
    }

    // Types a text whose results are ready, but have not reached the loop when it handles the keys.
    private void PressBehindALateResult(FinderRun run, string typed, params FzfKeyEvent[] keys)
    {
        part.OnF5 = async cancellationToken =>
        {
            searches.Hold();
            foreach (char character in typed)
            {
                await PressAsync(Keys.Of(character), cancellationToken);
            }

            searches.Finish();
            foreach (FzfKeyEvent key in keys)
            {
                await PressAsync(key, cancellationToken);
            }

            searches.Release();
        };
        run.Press(Keys.F5);
    }

    private async Task SearchWithoutEndAsync(char typed, CancellationToken cancellationToken)
    {
        searches.Hold();
        await PressAsync(Keys.Of(typed), cancellationToken);
        searches.RunStep();
    }

    // The first lines are being searched when the rest is read and its own search asked for.
    private async Task ReadTheRestBehindAPartialSearchAsync(ScriptedCandidates candidates, string rest)
    {
        await UntilAsync(() => part.Session.Candidates.Count == 1);
        searches.RunStep();
        candidates.Send(rest).End();
        await UntilAsync(() => !part.Session.Candidates.IsReading);
    }

    // Looks at the finder from its own loop, between two steps, until it is as asked.
    private async Task UntilAsync(Func<bool> isSo)
    {
        TaskCompletionSource seen = new(TaskCreationOptions.RunContinuationsAsynchronously);
        part.Session.Work.Post(LookAsync);
        await seen.Task.WaitAsync(FinderRun.Patience);

        ValueTask LookAsync(CancellationToken cancellationToken)
        {
            if (isSo())
            {
                seen.SetResult();
            }
            else
            {
                part.Session.Work.Post(LookAsync);
            }

            return ValueTask.CompletedTask;
        }
    }

    private ValueTask PressAsync(FzfKeyEvent key, CancellationToken cancellationToken) => part.Session.Rounds.HandleAsync(key, cancellationToken);
}
