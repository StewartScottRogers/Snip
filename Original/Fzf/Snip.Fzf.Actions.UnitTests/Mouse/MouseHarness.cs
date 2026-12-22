using System.Globalization;
using System.Text;
using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Session.Selection;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>
/// The mouse handler over <c>seq N</c> on a screen laid out from fzf options, constraining the list after each event as
/// fzf does when it draws. The tests' expected values were measured with fzf 0.76.0 in WSL on 2026-12-21, sending SGR
/// mouse reports 0.12 s apart: cursor, marks and <c>$FZF_CLICK_*</c> under <c>script</c> (<c>stty rows 10 cols 40</c>,
/// Enter's output and <c>execute-silent(env ...)</c>), scroll bars and preview sizes from <c>tmux capture-pane</c> (60x14).
/// </summary>
/// <remarks>
/// A script is events with a blank between them, <c>KIND:COLUMN:ROW</c> counted from 1 as the terminal reports them:
/// <c>d</c>, <c>g</c> and <c>u</c> press, drag and release the left button, <c>r</c> and <c>R</c> press and release the
/// right, <c>m</c> and <c>M</c> the middle, <c>c</c> and <c>C</c> the left with Ctrl; <c>w</c> and <c>W</c> turn the wheel
/// up and down, <c>s</c> and <c>S</c> with Shift; <c>h</c> is a sideways wheel turn; <c>z:MILLISECONDS</c> waits.
/// </remarks>
internal sealed class MouseHarness
{
    private readonly ManualClock clock = new();
    private readonly FzfMouseHandler handler;
    private readonly FzfMovementSettings movement;

    public MouseHarness(int count, params string[] arguments)
        : this(new TerminalSize(40, 10), count, string.Empty, arguments)
    {
    }

    public MouseHarness(TerminalSize terminal, int count, string query, params string[] arguments)
    {
        FzfOptions options = FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), _ => false).Options!;
        FzfLayoutSettings settings = FzfLayoutSettings.From(options, FzfBorderStyles.UnixDefault);
        FzfScreenLayout layout = FzfScreenLayout.Compute(terminal, settings);
        movement = new FzfMovementSettings { Layout = settings.Layout };
        Selection = new FzfSelection(new FzfSelectionSettings { Multi = arguments.Contains("-m") ? int.MaxValue : 0 });
        Selection.ApplyResults(new FzfMatchResult(
            [.. Enumerable.Range(1, count).Select(number => FzfMatchedItem.Unranked(FzfSessionItem.Create(number - 1, Encoding.UTF8.GetBytes($"{number}"), new FzfFilterSettings())))],
            string.Empty, count, false, true, default, 0));
        int listLines = layout.List.Content.Height - layout.InputLinesInList - layout.HeaderLinesInList;
        Viewport = new FakeListViewport(Math.Max(0, listLines), arguments.Contains("--gap") ? 1 : 0);
        Finder = new FakeMouseFinder(terminal, settings, Viewport, () => Selection.Results.Count, () => Selection.MarkedCount);
        Query = new FakeQueryService(query);
        FzfActionContext context = new();
        context.Provide(Selection);
        context.Provide(movement);
        context.Provide(Clicks);
        context.Provide(Query.Editor);
        context.Provide<IFzfListViewport>(Viewport);
        context.Provide<IFzfQueryService>(Query);
        context.Provide<IFzfMouseScreen>(Finder);
        context.Provide<IFzfMousePreview>(Finder);
        context.Provide<IFzfExitRequests>(Finder);
        context.Provide<IFzfDispatchState>(Finder);
        _ = new FzfActionDispatcher(KeymapFixture.Build(arguments), Registry(), context);
        handler = new FzfMouseHandler(context, isMouseEnabled: !arguments.Contains("--no-mouse"), clock);
    }

    public FzfSelection Selection { get; }

    public FakeListViewport Viewport { get; }

    public FakeMouseFinder Finder { get; }

    public FakeQueryService Query { get; }

    public FzfSectionClicks Clicks { get; } = new();

    /// <summary>Gets what the logging actions ran: <c>execute-silent</c>'s argument, <c>preview-up</c> and <c>preview-down</c>.</summary>
    public List<string> Log { get; } = [];

    /// <summary>Gets what Enter prints now, '|' between the lines: the marked items, or the one under the cursor.</summary>
    public string Accepted => Selection.MarkedCount > 0
        ? string.Join("|", Selection.Marks.Select(item => item.OriginalText))
        : Selection.Current?.Item.OriginalText ?? string.Empty;

    /// <summary>Plays the events until one ends the finder.</summary>
    /// <returns>How the last event's round ended.</returns>
    public async Task<FzfDispatchOutcome> PlayAsync(string script)
    {
        FzfDispatchOutcome outcome = FzfDispatchOutcome.Completed;
        foreach (string[] step in script.Split(' ').Select(step => step.Split(':')))
        {
            if (step[0] == "z")
            {
                clock.Advance(TimeSpan.FromMilliseconds(int.Parse(step[1], CultureInfo.InvariantCulture)));
                continue;
            }

            outcome = await handler.HandleAsync(Event(step), CancellationToken.None);
            clock.Advance(TimeSpan.FromMilliseconds(120));
            FzfListConstraint.Apply(Selection, Viewport, movement.ScrollOff);
            Finder.DrawList();
            if (outcome != FzfDispatchOutcome.Completed)
            {
                break;
            }
        }

        return outcome;
    }

    private static FzfMouseEvent Event(string[] step)
    {
        (FzfMouseButton button, bool isPressed, FzfKeyModifiers modifiers) = step[0] switch
        {
            "d" or "g" => (FzfMouseButton.Left, true, FzfKeyModifiers.None),
            "u" => (FzfMouseButton.Left, false, FzfKeyModifiers.None),
            "r" => (FzfMouseButton.Right, true, FzfKeyModifiers.None),
            "R" => (FzfMouseButton.Right, false, FzfKeyModifiers.None),
            "m" => (FzfMouseButton.Middle, true, FzfKeyModifiers.None),
            "M" => (FzfMouseButton.Middle, false, FzfKeyModifiers.None),
            "c" => (FzfMouseButton.Left, true, FzfKeyModifiers.Ctrl),
            "C" => (FzfMouseButton.Left, false, FzfKeyModifiers.Ctrl),
            "w" => (FzfMouseButton.ScrollUp, true, FzfKeyModifiers.None),
            "W" => (FzfMouseButton.ScrollDown, true, FzfKeyModifiers.None),
            "s" => (FzfMouseButton.ScrollUp, true, FzfKeyModifiers.Shift),
            "S" => (FzfMouseButton.ScrollDown, true, FzfKeyModifiers.Shift),
            "h" => (FzfMouseButton.None, true, FzfKeyModifiers.None),
            _ => throw new AssertFailedException($"Unknown event '{step[0]}'."),
        };
        int column = int.Parse(step[1], CultureInfo.InvariantCulture) - 1;
        int row = int.Parse(step[2], CultureInfo.InvariantCulture) - 1;
        return new FzfMouseEvent(row, column, button, isPressed, IsDoubleClick: false, modifiers);
    }

    private FzfActionRegistry Registry()
    {
        FzfActionRegistry registry = new();
        new FzfMovementActions().Register(registry);
        new SelectionActionGroup().Register(registry);
        new FzfMouseActionGroup().Register(registry);
        foreach (string name in new[] { "execute-silent", "preview-up", "preview-down" })
        {
            registry.Add(new ScriptedAction(name, (_, action) =>
            {
                Log.Add(action.Argument ?? name);
                return FzfActionResult.Continue;
            }));
        }

        return registry;
    }
}
