using System.Text;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Filter;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Session.Editing;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary>
/// The selection group over named items in a finder of fakes: the cursor starts on the first entry (fzf's bottom row),
/// and stand-in <c>down</c> and <c>up</c> actions move it as the movement group does (<c>down</c> towards the first
/// entry under <c>--layout=default</c>, away from it otherwise).
/// </summary>
internal sealed class SelectionHarness
{
    private readonly FzfSessionItem[] items;

    public SelectionHarness(string lines, int multi = 0, params string[] arguments)
    {
        items = [.. lines.Split('|', StringSplitOptions.RemoveEmptyEntries).Select((line, index) => FzfSessionItem.Create(index, Encoding.UTF8.GetBytes(line), new FzfFilterSettings()))];
        Selection = new FzfSelection(new FzfSelectionSettings { Multi = multi });
        Show(lines);
        FzfActionRegistry registry = new();
        new SelectionActionGroup().Register(registry);
        registry.Add(new ScriptedAction("down", (_, _) => Move(-1)));
        registry.Add(new ScriptedAction("up", (_, _) => Move(1)));
        Context.Provide(Selection);
        Context.Provide(Editor);
        Context.Provide<IFzfExitRequests>(Finder);
        Context.Provide<IFzfSearchSwitches>(Finder);
        Context.Provide<IFzfInputSwitch>(Finder);
        Context.Provide<IFzfPreviewWindowSwitch>(Finder);
        Context.Provide<IFzfItemExclusion>(Finder);
        Context.Provide<IFzfSourceProgress>(Finder);
        Context.Provide<IFzfListLayout>(Finder);
        Context.Provide<IFzfDispatchState>(Finder);
        Dispatcher = new FzfActionDispatcher(KeymapFixture.Build(arguments), registry, Context);
    }

    public FzfSelection Selection { get; }

    public FzfQueryEditor Editor { get; } = new();

    public FakeFinder Finder { get; } = new();

    public FzfActionContext Context { get; } = new();

    public FzfActionDispatcher Dispatcher { get; }

    /// <summary>Gets the text of the item under the cursor, or empty when nothing matched.</summary>
    public string Current => Selection.Current?.Item.OriginalText ?? string.Empty;

    /// <summary>Gets the marked items' texts in marking order, '|' between them.</summary>
    public string Marks => string.Join("|", Selection.Marks.Select(item => item.OriginalText));

    /// <summary>Gets the exit request's items' texts, '|' between them.</summary>
    public string Accepted => string.Join("|", Finder.ExitRequest!.Items.Select(item => item.OriginalText));

    /// <summary>Lists the named items ('|' between them, empty for none) as the current matches, keeping the cursor's position.</summary>
    public void Show(string lines) => Selection.ApplyResults(new FzfMatchResult(
        [.. lines.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(line => FzfMatchedItem.Unranked(items.First(item => item.OriginalText == line)))],
        string.Empty,
        items.Length,
        true,
        true,
        default,
        0));

    public ValueTask<FzfActionResult> Run(params string[] names) =>
        Dispatcher.RunAsync([.. names.Select(name => new FzfBoundAction(name, null, FzfActionArgumentForm.None))], CancellationToken.None);

    public ValueTask<FzfDispatchOutcome> Press(string key) => Dispatcher.DispatchAsync(FzfBindingTrigger.Key(key), CancellationToken.None);

    private FzfActionResult Move(int towardsLastEntry)
    {
        Selection.MoveCursor(Finder.Layout == FzfLayout.Default ? towardsLastEntry : -towardsLastEntry, cycle: false);
        return FzfActionResult.Continue;
    }
}
