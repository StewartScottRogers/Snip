using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// <c>transform(...)</c> and <c>transform-NAME(...)</c>: which output they use and what they do with it. Measured on
/// fzf 0.76.0 (Linux, WSL, tmux, 2026-12-21).
/// </summary>
[TestClass]
public sealed class FzfTransformActionTests
{
    [TestMethod]
    [DataRow("a\r\n\nb", 0, "a")]
    [DataRow("z\n", 3, "z")]
    [DataRow("", 0, "")]
    [DataRow("", 3, "")]
    public async Task TransformPrompt_TakesTheFirstLine_WhateverTheExitCode(string output, int exitCode, string prompt)
    {
        TransformHarness harness = new TransformHarness().Printing(output, exitCode);

        await harness.Run("transform-prompt", "cmd");

        Assert.AreEqual(prompt, harness.Finder.Prompt);
    }

    [TestMethod]
    public async Task TransformPrompt_CommandThatCannotStart_EmptiesIt()
    {
        TransformHarness harness = new();
        harness.Runner.Respond(FzfProcessResult.NotStarted("no shell"));

        await harness.Run("transform-prompt", null);

        Assert.AreEqual(string.Empty, harness.Finder.Prompt);
    }

    [TestMethod]
    public async Task TransformHeader_TakesEveryLine()
    {
        TransformHarness harness = new TransformHarness().Printing("h1\nh2\n");

        await harness.Run("transform-header", "cmd");

        CollectionAssert.AreEqual(new[] { "h1", "h2" }, harness.Finder.Header.ToArray());
    }

    [TestMethod]
    public async Task TransformQueryAndSearch_SetTheQueryAndTheSearchedText()
    {
        TransformHarness harness = new TransformHarness().Printing("new\n").Printing("other\n");

        await harness.Run("transform-query", "cmd");
        await harness.Run("transform-search", "cmd");

        Assert.AreEqual("new", harness.Query.Editor.TextBeforeCursor);
        Assert.AreEqual("other", harness.Query.SearchInput.OverrideText);
    }

    [TestMethod]
    public async Task Command_GetsItsPlaceholdersQuoted_TheFinderState_AndNoInputOrErrorStream()
    {
        TransformHarness harness = new();
        harness.Query.Editor.ChangeQuery("it's");
        harness.Finder.CurrentItem = new FakePlaceholderItem(4, "b y");

        await harness.Run("transform-prompt", "echo {q} {2} {n} {f}");

        FzfProcessRequest request = harness.Runner.Requests.Single();
        CollectionAssert.AreEqual(new[] { "-c", "echo 'it'\\''s' 'y' 4 file:b y" }, request.CommandLine.Arguments.ToArray());
        Assert.AreEqual("sh", request.CommandLine.Program);
        Assert.IsFalse(request.CommandLine.NewProcessGroup);
        Assert.Contains(new KeyValuePair<string, string>("FZF_QUERY", "it's"), request.Environment);
        Assert.Contains(new KeyValuePair<string, string>("FZF_PROMPT", "> "), request.Environment);
        Assert.AreEqual(FzfInputMode.None, request.StandardInputMode);
        Assert.AreEqual(FzfOutputMode.Discard, request.StandardError);
        CollectionAssert.AreEqual(new[] { "file:b y" }, harness.Finder.DeletedFiles);
    }

    [TestMethod]
    public async Task Command_RunsEvenWhenNoItemMatches()
    {
        TransformHarness harness = new();

        await harness.Run("transform-prompt", "echo [{}]");

        CollectionAssert.AreEqual(new[] { "echo []" }, harness.Commands);
    }

    [TestMethod]
    public async Task Transform_RunsItsOutputsActionsInOrder_BeforeTheRestOfTheList()
    {
        TransformHarness harness = new TransformHarness("--bind", "ctrl-x:transform(cmd)+put(d)").Printing("\r\nput(a)+change-prompt(P)+change-query(b)+put(c)\r\n", exitCode: 4);

        await harness.Press("ctrl-x");

        Assert.AreEqual("bcd", harness.Query.Editor.Text);
        Assert.AreEqual("P", harness.Finder.Prompt);
    }

    [TestMethod]
    [DataRow("nope")]
    [DataRow("put(a)+nope")]
    [DataRow("")]
    [DataRow("put(a)+put")]
    public async Task Transform_OutputThatIsNoActionList_RunsNothing_AndTheListGoesOn(string output)
    {
        TransformHarness harness = new TransformHarness("--bind", "ctrl-x:transform(cmd)+put(d)").Printing(output);

        await harness.Press("ctrl-x");

        Assert.AreEqual("d", harness.Query.Editor.Text);
    }

    [TestMethod]
    [DataRow("x", "1x")]
    [DataRow("space", "1 ")]
    public async Task Transform_FromACharacterKey_MayPutTheCharacter(string key, string query)
    {
        TransformHarness harness = new TransformHarness("--bind", $"{key}:transform(cmd)").Printing("put(1)+put\n");

        await harness.Press(key);

        Assert.AreEqual(query, harness.Query.Editor.Text);
    }

    [TestMethod]
    public async Task Transform_OutputThatEndsTheFinder_StopsTheListToo()
    {
        TransformHarness harness = new TransformHarness("--bind", "ctrl-x:transform(cmd)+put(d)").Printing("accept");

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("ctrl-x"));

        Assert.AreEqual(string.Empty, harness.Query.Editor.Text);
    }
}
