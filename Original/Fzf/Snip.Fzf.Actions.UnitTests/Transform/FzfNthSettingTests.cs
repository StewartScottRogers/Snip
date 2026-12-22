namespace Snip.Fzf.Actions.Transform;

/// <summary><c>change-nth</c>, <c>change-with-nth</c> and their transforms. Measured on fzf 0.76.0 (WSL, tmux, 2026-12-21) through <c>FZF_NTH</c> and <c>FZF_WITH_NTH</c>.</summary>
[TestClass]
public sealed class FzfNthSettingTests
{
    [TestMethod]
    [DataRow("2", "1|2|zz||1..", "..|1|2|..")]
    [DataRow("", "..|2", "2|..|2")]
    [DataRow("", "2|", "2||2")]
    [DataRow("2", "zz", "2|2")]
    [DataRow("2", "-1..2", "2")]
    [DataRow("", "-1|2..3,4..|..-2|1..2", "-1|2..3,4..|..-2|..2|-1")]
    public async Task ChangeNth_StepsThroughItsValues(string initial, string values, string steps)
    {
        TransformHarness harness = new("--bind", $"ctrl-x:change-nth({values})");
        harness.Finder.InitialNth = harness.Finder.Nth = initial;
        List<string> seen = [];

        foreach (string _ in steps.Split('|'))
        {
            await harness.Press("ctrl-x");
            seen.Add(harness.Finder.Nth);
        }

        Assert.AreEqual(steps, string.Join("|", seen));
    }

    [TestMethod]
    [DataRow("1|2", "2", 0)]
    [DataRow("0", "2", 0)]
    [DataRow("2", "2", 0)]
    [DataRow("..", "..", 1)]
    [DataRow("", "3", 1)]
    public async Task TransformNth_TakesOneValue_AndSearchesAgainWhenItChanges(string output, string nth, int searches)
    {
        TransformHarness harness = new TransformHarness().Printing(output);
        harness.Finder.Nth = "2";
        harness.Finder.InitialNth = "3";

        await harness.Run("transform-nth", "cmd");

        Assert.AreEqual(nth, harness.Finder.Nth);
        Assert.AreEqual(searches, harness.Finder.Searches);
    }

    [TestMethod]
    public async Task ChangeNth_TheSameTextBoundTwice_StepsEachBindingByItself()
    {
        TransformHarness harness = new("--bind", "ctrl-x:change-nth(1|2|3),ctrl-y:change-nth(1|2|3)");

        await harness.Press("ctrl-x");
        await harness.Press("ctrl-x");
        harness.Finder.Nth = "4";
        await harness.Press("ctrl-y");

        Assert.AreEqual("1", harness.Finder.Nth);
    }

    [TestMethod]
    public async Task ChangeWithNth_StepsThroughItsValues_AnEmptyOneRestoringTheStartingOne()
    {
        TransformHarness harness = new("--bind", "ctrl-x:change-with-nth(1|{2}:{n}|bad|)");
        harness.Finder.InitialWithNth = harness.Finder.WithNth = "1..";
        List<string> seen = [];

        for (int press = 0; press < 4; press++)
        {
            await harness.Press("ctrl-x");
            seen.Add(harness.Finder.WithNth);
        }

        CollectionAssert.AreEqual(new[] { "1", "{2}:{n}", "1..", "1" }, seen);
        Assert.AreEqual(4, harness.Finder.Searches);
    }

    [TestMethod]
    [DataRow("bad", "1..")]
    [DataRow("0", "1..")]
    [DataRow("1..", "1..")]
    [DataRow("{0}q", "{0}q")]
    public async Task TransformWithNth_InvalidValue_IsIgnored(string output, string withNth)
    {
        TransformHarness harness = new TransformHarness().Printing(output);
        harness.Finder.InitialWithNth = harness.Finder.WithNth = "1..";

        await harness.Run("transform-with-nth", "cmd");

        Assert.AreEqual(withNth, harness.Finder.WithNth);
    }

    [TestMethod]
    public async Task WithNth_InAFinderStartedWithoutIt_DoesNothing_AndRunsNoCommand()
    {
        TransformHarness harness = new();

        await harness.Run("change-with-nth", "1");
        await harness.Run("transform-with-nth", "cmd");
        await harness.Run("bg-transform-with-nth", "cmd");
        harness.Background.StartQueued();

        Assert.AreEqual(string.Empty, harness.Finder.WithNth);
        Assert.IsEmpty(harness.Runner.Requests);
    }

    [TestMethod]
    public void Next_WithoutAnArgument_IsTheEmptyValue() =>
        Assert.AreEqual(string.Empty, new FzfValueCycle().Next(new("change-nth", null, default), _ => true, _ => true));
}
