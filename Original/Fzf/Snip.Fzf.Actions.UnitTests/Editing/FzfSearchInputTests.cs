using Snip.Fzf.Session.Editing;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// What the matcher searches, as fzf 0.76.0's <c>Terminal.Input</c> answers: the <c>search(...)</c> override while
/// the query is unchanged since, searched even with searching off; otherwise the query and whether searching is off.
/// </summary>
[TestClass]
public sealed class FzfSearchInputTests
{
    [TestMethod]
    public void Read_WithoutAnOverride_GivesTheQueryAndWhetherSearchingIsOff()
    {
        FzfSearchInput input = new(new FzfQueryEditor("an", wordSeparator: null));

        Assert.AreEqual(new FzfSearchQuery("an", SearchPaused: true), input.Read(searchDisabled: true));
        Assert.AreEqual(new FzfSearchQuery("an", SearchPaused: false), input.Read(searchDisabled: false));
        Assert.IsNull(input.OverrideText);
    }

    [TestMethod]
    public void Read_WithAnOverride_SearchesIt_EvenWithSearchingOff()
    {
        FzfSearchInput input = new(new FzfQueryEditor("an", wordSeparator: null));

        input.Override("ch");

        Assert.AreEqual(new FzfSearchQuery("ch", SearchPaused: false), input.Read(searchDisabled: true));
        Assert.AreEqual("ch", input.OverrideText);
    }

    [TestMethod]
    public void Read_AfterAnEditThatLeavesTheText_KeepsTheOverride()
    {
        FzfQueryEditor editor = new("an", wordSeparator: null);
        FzfSearchInput input = new(editor);
        input.Override("ch");

        editor.BackwardChar();
        editor.ChangeQuery("an");

        Assert.AreEqual("ch", input.OverrideText);
    }

    [TestMethod]
    public void Read_AfterAnEditThatChangesTheText_DropsTheOverride()
    {
        FzfQueryEditor editor = new("an", wordSeparator: null);
        FzfSearchInput input = new(editor);
        input.Override("ch");

        editor.BackwardDeleteChar();

        Assert.IsNull(input.OverrideText);
        Assert.AreEqual(new FzfSearchQuery("a", SearchPaused: true), input.Read(searchDisabled: true));
    }

    [TestMethod]
    public void Constructor_RefusesNoEditor() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfSearchInput(null!));

    [TestMethod]
    public void Override_RefusesNoText() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfSearchInput(new FzfQueryEditor()).Override(null!));
}
