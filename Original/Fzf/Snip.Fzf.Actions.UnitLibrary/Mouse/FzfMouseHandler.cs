using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Session.Selection;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>
/// fzf 0.76.0's mouse handling, translated from <c>actMouse</c> in <c>src/terminal.go</c> (MIT): finds what a mouse event
/// is on, moves the cursor, the query's cursor, a scroll bar or the preview's border there, and runs what the click,
/// double click, wheel turn, <c>click-header</c> or <c>click-footer</c> is bound to.
/// </summary>
/// <remarks>
/// The finder provides, besides the services the bound actions need: <see cref="IFzfMouseScreen"/>,
/// <see cref="IFzfMousePreview"/>, <see cref="FzfSectionClicks"/>, <see cref="FzfSelection"/>, <c>IFzfListViewport</c>
/// and <c>IFzfQueryService</c>.
/// </remarks>
public sealed class FzfMouseHandler
{
    // Closes the round's list of triggers. fzf matches --expect against the raw mouse event, which only double-click
    // names; as the last trigger this one keeps --expect left-click from ending the finder. Nothing can bind it.
    private static readonly FzfBindingTrigger MouseInput = FzfBindingTrigger.Event("mouse");

    private readonly FzfActionContext context;
    private readonly bool isMouseEnabled;
    private readonly FzfClickTracker clicks;
    private readonly FzfPreviewDrag previewDrag;
    private readonly FzfListPointer list;

    /// <summary>A handler with no button held.</summary>
    /// <param name="context">The finder's services.</param>
    /// <param name="isMouseEnabled">False under <c>--no-mouse</c>, when every event is ignored.</param>
    /// <param name="clock">Times double clicks.</param>
    public FzfMouseHandler(FzfActionContext context, bool isMouseEnabled, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(clock);
        this.context = context;
        this.isMouseEnabled = isMouseEnabled;
        clicks = new FzfClickTracker(clock);
        previewDrag = new FzfPreviewDrag(context);
        list = new FzfListPointer(context);
    }

    /// <summary>Handles one mouse event as one round of actions.</summary>
    /// <param name="mouse">
    /// The event, its row counted from the finder's top row (which <c>--height</c> puts below the terminal's). Its
    /// <see cref="FzfMouseEvent.IsDoubleClick"/> is not read: the handler times double clicks itself.
    /// </param>
    /// <param name="cancellationToken">Cancels the running action.</param>
    /// <returns>
    /// How the round ended; <see cref="FzfDispatchOutcome.ExpectedKey"/> only for a double click, anywhere on the screen,
    /// under <c>--expect double-click</c>.
    /// </returns>
    public async ValueTask<FzfDispatchOutcome> HandleAsync(FzfMouseEvent mouse, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mouse);
        if (!isMouseEnabled)
        {
            return FzfDispatchOutcome.Completed;
        }

        FzfPointer pointer = clicks.Track(mouse);
        if (pointer.IsDoubleClick && context.Get<FzfKeymap>().IsExpected(FzfBindingTrigger.Key("double-click")))
        {
            return FzfDispatchOutcome.ExpectedKey;
        }

        return FindTrigger(pointer, mouse) is FzfBindingTrigger trigger
            ? await context.Get<FzfActionDispatcher>().DispatchAsync([trigger, MouseInput], cancellationToken)
            : FzfDispatchOutcome.Completed;
    }

    private FzfBindingTrigger? FindTrigger(FzfPointer pointer, FzfMouseEvent mouse)
    {
        FzfScreenLayout layout = context.Get<IFzfMouseScreen>().Layout;
        ReleaseDrags(pointer, layout);
        if (mouse.Button is FzfMouseButton.ScrollUp or FzfMouseButton.ScrollDown)
        {
            return WheelTrigger(pointer, mouse, layout);
        }

        return IsTakenByPreview(pointer, layout) || IsTakenByInput(pointer, layout) ? null : SectionOrListTrigger(pointer, mouse, layout);
    }

    private bool IsTakenByPreview(FzfPointer pointer, FzfScreenLayout layout) =>
        pointer.IsDown && layout.Preview is FzfSection preview && previewDrag.TryDrag(pointer, layout, preview);

    private bool IsTakenByInput(FzfPointer pointer, FzfScreenLayout layout)
    {
        if (layout.Input is not FzfSection input || !pointer.IsIn(input.Content))
        {
            return false;
        }

        ClickInput(pointer, input.Content);
        return true;
    }

    private FzfBindingTrigger? SectionOrListTrigger(FzfPointer pointer, FzfMouseEvent mouse, FzfScreenLayout layout) =>
        pointer.IsClick && ClickedSection(pointer, layout) is FzfSection section
            ? SectionTrigger(pointer, layout, section)
            : list.Handle(pointer, mouse);

    private void ReleaseDrags(FzfPointer pointer, FzfScreenLayout layout)
    {
        if (!pointer.IsDown)
        {
            list.Release();
        }

        if (!pointer.IsDown || layout.Preview is null)
        {
            previewDrag.Release();
        }
    }

    private FzfBindingTrigger? WheelTrigger(FzfPointer pointer, FzfMouseEvent mouse, FzfScreenLayout layout)
    {
        if (pointer.IsIn(layout.List.Content) && context.Get<FzfSelection>().Results.Count > 0)
        {
            return FzfMouseTriggers.OfListWheel(mouse);
        }

        return layout.Preview is FzfSection preview && pointer.IsIn(preview.Content) ? FzfMouseTriggers.OfPreviewWheel(mouse) : null;
    }

    private void ClickInput(FzfPointer pointer, FzfRectangle input)
    {
        int promptRow = context.Get<IFzfMouseScreen>().LayoutSettings.Layout == FzfLayout.Reverse ? 0 : input.Height - 1;
        if (pointer.Row - input.Top == promptRow)
        {
            FzfQueryPointer.MoveCursor(context, pointer.Column - input.Left);
        }
    }

    private static FzfSection? ClickedSection(FzfPointer pointer, FzfScreenLayout layout) =>
        new[] { layout.Header, layout.HeaderLines, layout.Footer }.FirstOrDefault(section => section is not null && pointer.IsIn(section.Content));

    private FzfBindingTrigger? SectionTrigger(FzfPointer pointer, FzfScreenLayout layout, FzfSection section)
    {
        int line = pointer.Row - section.Content.Top + 1;
        int column = pointer.Column - section.Content.Left - Indent(section.Border, layout.List.Border) + 1;
        if (column < 1)
        {
            return null;
        }

        FzfSectionClicks sectionClicks = context.Get<FzfSectionClicks>();
        if (section == layout.Footer)
        {
            sectionClicks.ClickFooter(line, column);
            return FzfTriggerEvents.ClickFooter;
        }

        sectionClicks.ClickHeader(line + HeaderLinesAbove(layout, section), column);
        return FzfTriggerEvents.ClickHeader;
    }

    // The header lines of the other header window, when it is above this one.
    private int HeaderLinesAbove(FzfScreenLayout layout, FzfSection section)
    {
        FzfLayoutSettings settings = context.Get<IFzfMouseScreen>().LayoutSettings;
        bool isTextFirst = settings.Layout == FzfLayout.Reverse;
        if (section == layout.HeaderLines)
        {
            return isTextFirst ? settings.HeaderTextLines : 0;
        }

        return isTextFirst || layout.HeaderLines is null ? 0 : settings.HeaderLines;
    }

    // fzf's headerIndent: the text lines up with the items, less what the section's own border already indents it by.
    private int Indent(FzfBorderStyle border, FzfBorderStyle listBorder)
    {
        int signs = context.Get<IFzfMouseScreen>().SignColumns;
        int indent = signs + (listBorder.HasLeft() ? FzfBorderEdges.SideColumns : 0);
        bool isIndentedByBorder = border.HasLeft() || (border == FzfBorderStyle.Inline && listBorder.HasLeft());
        return isIndentedByBorder ? Math.Max(0, indent - FzfBorderEdges.SideColumns) : indent;
    }
}
