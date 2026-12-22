using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Commands;

/// <summary>
/// <c>execute</c>, <c>execute-silent</c> and <c>execute-multi</c>: the command each asks for, and when none is asked for.
/// Measured on fzf 0.76.0 under tmux (2026-12-21) with the lines <c>a 1</c>, <c>b 2</c>, <c>c 3</c>.
/// </summary>
[TestClass]
public sealed class FzfExecuteActionTests
{
    [TestMethod]
    [DataRow("execute(echo {} {2} {n})", "terminal: echo 'a 1' '1' 0")]
    [DataRow("execute:echo {}", "terminal: echo 'a 1'")]
    [DataRow("execute[echo {}]", "terminal: echo 'a 1'")]
    [DataRow("execute-silent(echo {})", "silent: echo 'a 1'")]
    [DataRow("execute-silent~echo {q}~", "silent: echo ''")]
    [DataRow("execute-multi(echo {})", "terminal: echo 'a 1'")]
    [DataRow("execute-silent(one)+execute(two)", "silent: one|terminal: two")]
    public async Task ExecuteAsync_EachForm_AsksForTheExpandedCommand(string actions, string expected)
    {
        CommandHarness harness = new(actions);

        FzfDispatchOutcome outcome = await harness.PressAsync();

        Assert.AreEqual(expected, harness.Requests);
        Assert.AreEqual(FzfDispatchOutcome.Completed, outcome);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithMarks_OnlyExecuteMultiReadsThemWithoutPlus()
    {
        CommandHarness harness = new("execute-multi(echo M{}/{1}/{n})+execute-silent(echo S{} {+})");
        IReadOnlyList<IFzfPlaceholderItem> lines = harness.Finder.MatchedItems;
        harness.Finder.CurrentItem = lines[2];
        harness.Finder.SelectedItems = [lines[0], lines[1]];

        await harness.PressAsync();

        Assert.AreEqual("terminal: echo M'a 1' 'b 2'/'a' 'b'/0 1|silent: echo S'c 3' 'a 1' 'b 2'", harness.Requests);
    }

    [TestMethod]
    public async Task ExecuteAsync_NothingMatches_RunsOnlyWhatDoesNotNeedTheCurrentItem()
    {
        CommandHarness harness = new("execute-silent(A{})+execute-silent(B)+execute-silent(C{q})+execute-silent(D{+})+execute-silent(E{*})+execute-multi(F{})");
        harness.Finder.List();
        harness.Finder.Query = "zzz";

        await harness.PressAsync();

        Assert.AreEqual("silent: B|silent: C'zzz'|silent: E", harness.Requests);
    }

    [TestMethod]
    public async Task ExecuteAsync_FilePlaceholder_KeepsTheFileUntilTheCommandEnds()
    {
        CommandHarness harness = new("execute-silent(cat {f})");
        TaskCompletionSource ended = new();
        harness.Finder.WhileExecuting = (_, _) => new ValueTask(ended.Task);

        ValueTask<FzfDispatchOutcome> press = harness.PressAsync();
        string whileRunning = harness.Finder.Files["file1"];
        ended.SetResult();
        await press;

        Assert.AreEqual("silent: cat file1", harness.Requests);
        Assert.AreEqual("a 1\n", whileRunning);
        Assert.IsEmpty(harness.Finder.Files);
    }

    [TestMethod]
    public async Task ExecuteAsync_Cancelled_PassesTheTokenAndDeletesTheFile()
    {
        CommandHarness harness = new("execute(cat {f})");
        using CancellationTokenSource source = new();
        await source.CancelAsync();
        harness.Finder.WhileExecuting = (_, token) =>
        {
            token.ThrowIfCancellationRequested();
            return ValueTask.CompletedTask;
        };

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(async () => await harness.PressAsync(source.Token));

        Assert.IsEmpty(harness.Finder.Files);
    }

    [TestMethod]
    public async Task ExecuteAsync_NullArguments_Throw()
    {
        FzfExecuteAction action = new();
        FzfBoundAction bound = new("execute", "ls", FzfActionArgumentForm.Delimited);

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await action.ExecuteAsync(null!, bound, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await action.ExecuteAsync(new(), null!, CancellationToken.None));
    }
}
