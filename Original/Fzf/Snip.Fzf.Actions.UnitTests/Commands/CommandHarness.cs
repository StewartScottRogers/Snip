using System.Text;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Commands;

/// <summary>Runs <c>--bind x:ACTIONS</c> through the built-in registry, as a key press, over a <see cref="FakeCommandFinder"/>.</summary>
internal sealed class CommandHarness
{
    private readonly FzfActionContext context = new();
    private readonly FzfActionDispatcher dispatcher;

    public CommandHarness(string actions)
    {
        Finder.List("a 1", "b 2", "c 3");
        FzfPlaceholderSettings settings = new(FzfShell.Choose(FzfPlatform.Unix, "/bin/sh", string.Empty), FzfPlaceholderDelimiter.Awk, false, "\n");
        context.Provide(new FzfPlaceholderExpander(settings, Finder));
        context.Provide<IFzfPlaceholderState>(Finder);
        context.Provide<IFzfCommandRequests>(Finder);
        context.Provide<IFzfDispatchState>(Finder);
        context.Provide(Selection);
        dispatcher = new FzfActionDispatcher(KeymapFixture.Build("--bind", "x:" + actions), FzfActionRegistry.BuiltIn(), context);
    }

    public FakeCommandFinder Finder { get; } = new();

    /// <summary>Gets a selection tracking its current item by its first field (<c>--track --id-nth=1</c>).</summary>
    public FzfSelection Selection { get; } = TrackingSelection();

    public string Requests => string.Join("|", Finder.Requests);

    public ValueTask<FzfDispatchOutcome> PressAsync(CancellationToken cancellationToken = default) =>
        dispatcher.DispatchAsync(FzfBindingTrigger.Key("x"), cancellationToken);

    private static FzfSelection TrackingSelection()
    {
        FzfSelection selection = new(new FzfSelectionSettings { Track = true, IdNth = [new FzfFieldRange(1, 1)] });
        FzfSessionItem item = FzfSessionItem.Create(0, Encoding.UTF8.GetBytes("a 1"), new FzfFilterSettings());
        selection.ApplyResults(new FzfMatchResult([FzfMatchedItem.Unranked(item)], string.Empty, 1, true, true, default, 0));
        return selection;
    }
}
