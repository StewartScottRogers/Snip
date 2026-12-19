using System.Text;
using System.Text.RegularExpressions;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Filter;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// The finder as the movement actions see it, over <c>seq N</c>: runs bound actions through the built-in registry and,
/// after each, constrains the list as fzf's <c>printList</c> does before drawing. The expected values of the tests that
/// use it were measured with fzf 0.76.0 under <c>script</c> in WSL on 2026-12-18 (<c>stty rows 10</c>: eight list
/// lines; <c>seq 20 | fzf --bind u:up,...</c>; Enter's output read for the cursor, and <c>jump-accept</c> then the
/// first label <c>a</c> for the entry at the scroll offset).
/// </summary>
internal sealed partial class MovementHarness
{
    private readonly FzfActionRegistry registry = FzfActionRegistry.BuiltIn();

    public MovementHarness(int count = 20, int maxItems = 8, FzfMovementSettings? settings = null, int gap = 0, int multi = 0)
    {
        Settings = settings ?? new FzfMovementSettings();
        Selection = new FzfSelection(new FzfSelectionSettings { Multi = multi });
        FzfSessionItem[] items = [.. Enumerable.Range(1, count).Select(number => FzfSessionItem.Create(number - 1, Encoding.UTF8.GetBytes($"{number}"), new FzfFilterSettings()))];
        Selection.ApplyResults(new FzfMatchResult([.. items.Select(FzfMatchedItem.Unranked)], string.Empty, count, false, true, default, 0));
        Viewport = new FakeListViewport(maxItems, gap);
        Raw = new FakeRawList(() => Selection.Results);
        Context.Provide(Selection);
        Context.Provide(Settings);
        Context.Provide<IFzfListViewport>(Viewport);
        Context.Provide<IFzfRawList>(Raw);
        Context.Provide(Jump);
    }

    public FzfActionContext Context { get; } = new();

    public FzfSelection Selection { get; }

    public FzfMovementSettings Settings { get; }

    public FakeListViewport Viewport { get; }

    public FakeRawList Raw { get; }

    public FzfJumpState Jump { get; } = new();

    /// <summary>Gets the item under the cursor, as Enter prints it; empty when nothing is listed.</summary>
    public string CursorItem => Selection.Current?.Item.OriginalText ?? string.Empty;

    /// <summary>Gets the item at the scroll offset, as the first jump label reaches it.</summary>
    public string OffsetItem => Selection.Results.Items[Viewport.Offset].Item.OriginalText;

    /// <summary>Runs each action as bound (<c>pos(3)</c> with its argument), drawing the list after each.</summary>
    public async Task<MovementHarness> RunAsync(params string[] actions)
    {
        foreach (string written in actions)
        {
            Match parts = BoundAction().Match(written);
            string name = parts.Groups["name"].Value;
            string? argument = parts.Groups["argument"].Success ? parts.Groups["argument"].Value : null;
            Assert.IsTrue(registry.TryGet(name, out IFzfAction? action), name);
            FzfBoundAction bound = new(name, argument, argument is null ? FzfActionArgumentForm.None : FzfActionArgumentForm.Delimited);
            Assert.AreEqual(FzfActionResult.Continue, await action.ExecuteAsync(Context, bound, CancellationToken.None));
            FzfListConstraint.Apply(Selection, Viewport, Settings.ScrollOff);
        }

        return this;
    }

    /// <summary>Runs <paramref name="action"/> <paramref name="times"/> times.</summary>
    public Task<MovementHarness> RepeatAsync(string action, int times) => RunAsync([.. Enumerable.Repeat(action, times)]);

    /// <summary>Marks the items read as <paramref name="lines"/>.</summary>
    public MovementHarness Mark(params string[] lines)
    {
        foreach (string line in lines)
        {
            Assert.IsTrue(Selection.Select(Selection.Results.Items.Single(entry => entry.Item.OriginalText == line).Item));
        }

        return this;
    }

    [GeneratedRegex(@"^(?<name>[a-z-]+)(?:\((?<argument>.*)\))?$", RegexOptions.CultureInvariant)]
    private static partial Regex BoundAction();
}
