using Snip.Fzf.Actions.Mouse;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Render.Preview;

namespace Snip.Fzf.Actions.Preview;

/// <summary>
/// The preview window as the preview actions change it: its command, its layout, whether it is shown and where its text
/// is scrolled to. It holds fzf 0.76.0's rules (<c>src/terminal.go</c>, MIT); the finder lays the screen out and runs the
/// commands it asks for, calls <see cref="LayOutAgain"/> when the terminal changes size, and calls <see cref="Refresh"/>
/// when the cursor, the marks or the results change.
/// </summary>
public sealed class FzfPreviewWindow : IFzfPreviewWindowSwitch, IFzfMousePreview
{
    private readonly FzfPreviewWindowSettings settings;
    private readonly IFzfPreviewScreen screen;
    private readonly IFzfPreviewCommands commands;
    private readonly FzfPlaceholderExpander expander;
    private readonly IFzfPlaceholderState state;
    private readonly FzfPreviewLayoutState main;
    private readonly FzfPreviewLayoutState? initialAlternative;
    private FzfPreviewLayoutState active;
    private bool isForced;

    /// <summary>Initializes a new instance of the <see cref="FzfPreviewWindow"/> class, not shown until <see cref="LayOutAgain"/> is first called.</summary>
    /// <param name="settings">What the options say.</param>
    /// <param name="screen">Lays out and draws.</param>
    /// <param name="commands">Runs the preview commands.</param>
    /// <param name="expander">Replaces the placeholders of the commands and of the scroll start.</param>
    /// <param name="state">What the placeholders read.</param>
    public FzfPreviewWindow(FzfPreviewWindowSettings settings, IFzfPreviewScreen screen, IFzfPreviewCommands commands, FzfPlaceholderExpander expander, IFzfPlaceholderState state)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(expander);
        ArgumentNullException.ThrowIfNull(state);
        this.settings = settings;
        this.screen = screen;
        this.commands = commands;
        this.expander = expander;
        this.state = state;
        main = FzfPreviewLayoutState.Of(settings.Layout);
        initialAlternative = main.Alternative;
        active = main;
        Command = settings.Command;
    }

    /// <summary>Gets the preview command template: <c>--preview</c>, or what <c>change-preview</c> set; empty for none.</summary>
    public string Command { get; private set; }

    /// <summary>Gets the layout in effect: the one asked for, or the alternative its threshold chose.</summary>
    public FzfPreviewWindowSpec ActiveLayout => active.Spec;

    /// <summary>Gets the lines the text has, or <see langword="null"/> when the window is not shown.</summary>
    public int? Height { get; private set; }

    /// <summary>Gets which part of the text is shown.</summary>
    public FzfPreviewText Text { get; } = new();

    /// <inheritdoc/>
    public bool IsPreviewShown => Height is not null;

    int IFzfMousePreview.LineCount => Text.LineCount;

    int IFzfMousePreview.Offset => Text.Offset;

    // fzf's canPreview: the command of a preview of size 0 runs without a window, unless it is hidden.
    private bool CanPreview => IsPreviewShown || (!active.HasSize && !active.Spec.Hidden);

    // fzf's needPreviewWindow.
    private bool NeedsWindow => Command.Length > 0 && active.HasSize;

    /// <summary>
    /// Lays the screen out again as it is, for the first frame, a new terminal size or a full redraw. A window this
    /// brings onto the screen gets its command run.
    /// </summary>
    public void LayOutAgain()
    {
        bool wasShown = IsPreviewShown;
        LayOut(isForced);
        if (!wasShown && IsPreviewShown)
        {
            Refresh();
        }
    }

    /// <summary>Runs the preview command for the finder's state now (<c>refresh-preview</c>); nothing without a command, or while the window is hidden (measured).</summary>
    public void Refresh() => Run(Command);

    /// <summary><c>preview(CMD)</c>: runs a command once in place of the preview command, showing the window even if hidden or without a preview command.</summary>
    /// <param name="command">The command template.</param>
    public void ShowOnce(string command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!IsPreviewShown)
        {
            LayOut(force: true);
        }

        Run(command);
    }

    /// <summary><c>change-preview(CMD)</c>: replaces the preview command and runs it; an empty one takes the window away, the same one does nothing (measured).</summary>
    /// <param name="command">The command template.</param>
    public void ChangeCommand(string command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command != Command)
        {
            Command = command;
            LayOut(force: false);
            Refresh();
        }
    }

    /// <summary><c>show-preview</c>: shows a window that is not shown, if there is a preview command.</summary>
    public void Show()
    {
        if (!IsPreviewShown && Command.Length > 0)
        {
            SwitchHidden();
        }
    }

    /// <summary><c>hide-preview</c>: hides the window if it is shown, forgetting its text.</summary>
    public void Hide()
    {
        if (IsPreviewShown)
        {
            SwitchHidden();
        }
    }

    /// <summary><c>toggle-preview</c>: hides a shown window; shows one that is not shown, if there is a preview command.</summary>
    public void Toggle()
    {
        if (IsPreviewShown || Command.Length > 0)
        {
            SwitchHidden();
        }
    }

    /// <summary>Hides the window for <c>close</c>, which leaves its command running.</summary>
    public void HidePreview()
    {
        FlipHidden();
        LayOut(force: false);
    }

    /// <summary><c>toggle-preview-wrap</c>: wraps the text's long lines, or stops, which also ends wrapping by word; nothing while the window is not shown (measured).</summary>
    public void ToggleWrap() => ChangeWrapping(layout => layout with { Wrap = !layout.Wrap, WrapWord = layout.WrapWord && !layout.Wrap });

    /// <summary><c>toggle-preview-wrap-word</c>: wraps by word, or stops wrapping; nothing while the window is not shown (measured).</summary>
    public void ToggleWrapWord() => ChangeWrapping(layout => layout with { Wrap = !layout.WrapWord, WrapWord = !layout.WrapWord });

    /// <summary>Scrolls the text to an offset, kept inside the text (or carried round it, with <c>cycle</c>); nothing while the window is not shown or all its text is.</summary>
    /// <param name="offset">The line to show first, from 0, which may be out of range.</param>
    public void ScrollTo(long offset)
    {
        if (Height is int height && Text.ScrollTo(offset, new FzfPreviewScrolling(ActiveLayout, height)))
        {
            screen.RedrawPreview();
        }
    }

    void IFzfMousePreview.ScrollBy(int lines) => ScrollTo((long)Text.Offset + lines);

    void IFzfMousePreview.ScrollTo(int offset, bool follow)
    {
        Text.DragTo(offset, follow);
        screen.RedrawPreview();
    }

    void IFzfMousePreview.Resize(int size)
    {
        active.Change(layout => layout with { Size = FzfSize.Fixed(size) });
        LayOut(force: true);
        screen.RedrawPreview();
    }

    /// <summary>
    /// <c>change-preview-window(LAYOUT)</c>, for one of its layouts: applies it onto the <c>--preview-window</c> layout,
    /// not the one now, except that the wrapping now carries over (measured). A layout that is not empty shows a preview that started hidden.
    /// </summary>
    /// <param name="layout">The layout, as in <c>--preview-window</c>; empty restores the one the finder started with.</param>
    public void ChangeLayout(string layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        FzfPreviewWindowSpec before = main.Spec;
        FzfPreviewWindowSpec? alternativeInUse = ReferenceEquals(main.Alternative, active) ? active.Spec : null;
        FzfInfoSeparator separator = SeparatorNow();
        ApplyOntoInitialLayout(layout, before);

        // Do not take away a window preview(...) forced onto the screen.
        bool keepsForced = IsPreviewShown && !active.Spec.Hidden;
        Redraw(FzfPreviewLayoutComparison.Compare(before, alternativeInUse, main.Spec), before, separator, keepsForced);
        if (ScrollExpressionOf(before) != ScrollExpressionOf(active.Spec))
        {
            ScrollTo(ScrollStart());
        }

        Text.ResetFollowing(main.Spec.Follow);
    }

    private static string? ScrollExpressionOf(FzfPreviewWindowSpec layout) => layout.Scroll?.Expression;

    private void Redraw(FzfPreviewLayoutDifference difference, FzfPreviewWindowSpec before, FzfInfoSeparator separator, bool keepsForced)
    {
        if (difference == FzfPreviewLayoutDifference.Window)
        {
            LayOut(keepsForced);
            RestartOrRedraw(before.Hidden);
            return;
        }

        if (difference == FzfPreviewLayoutDifference.Text)
        {
            screen.RedrawPreview();
        }

        UpdateSeparator(separator, keepsForced);
    }

    private void ApplyOntoInitialLayout(string layout, FzfPreviewWindowSpec before)
    {
        FzfPreviewWindowSpec start = settings.Layout with
        {
            Wrap = before.Wrap,
            WrapWord = before.WrapWord,
            Hidden = settings.Layout.Hidden && layout.Length == 0,
        };
        FzfPreviewWindowSpec changed = start.Apply(layout, settings.DefaultBorder);
        main.Replace(changed, ReferenceEquals(changed.Alternative, start.Alternative) ? initialAlternative : AlternativeOf(changed));
    }

    private static FzfPreviewLayoutState? AlternativeOf(FzfPreviewWindowSpec layout) =>
        layout.Alternative is null ? null : FzfPreviewLayoutState.Of(layout.Alternative);

    private void RestartOrRedraw(bool wasHidden)
    {
        if (wasHidden && IsPreviewShown)
        {
            Refresh();
        }
        else if (active.Spec.Hidden)
        {
            commands.Cancel();
        }
        else
        {
            screen.RedrawPreview();
        }
    }

    // The separator can change even when the layouts compare equal, as it depends on every layout of the chain.
    private void UpdateSeparator(FzfInfoSeparator before, bool keepsForced)
    {
        FzfInfoSeparator now = SeparatorNow();
        if (now.HasOwnLine != before.HasOwnLine)
        {
            LayOut(keepsForced);
            screen.RedrawPreview();
        }
        else if (now.Length != before.Length)
        {
            screen.RedrawInfo();
        }
    }

    private FzfInfoSeparator SeparatorNow() => screen.SeparatorFor(main.Spec, Command.Length > 0);

    private void SwitchHidden()
    {
        FlipHidden();
        LayOut(force: false);
        if (!CanPreview)
        {
            // Forgotten, so the old text does not show again before the next command prints.
            Text.LineCount = 0;
            commands.Cancel();
            return;
        }

        FzfExpandedCommand expanded = expander.Expand(Command, false, state);
        if (expanded.IsRunnable)
        {
            commands.Run(new FzfPreviewRequest(expanded, ScrollStart()));
        }
        else
        {
            expanded.Dispose();
        }
    }

    private void FlipHidden() => active.Change(layout => layout with { Hidden = !layout.Hidden });

    private void ChangeWrapping(Func<FzfPreviewWindowSpec, FzfPreviewWindowSpec> change)
    {
        if (IsPreviewShown)
        {
            active.Change(change);
            screen.RedrawPreview();
        }
    }

    private void Run(string template)
    {
        if (template.Length > 0 && CanPreview)
        {
            commands.Run(new FzfPreviewRequest(expander.Expand(template, false, state), ScrollStart()));
        }
    }

    private int ScrollStart() => Height is int height ? new FzfPreviewScrolling(ActiveLayout, height).Initial(ExpandPlaceholders) : 0;

    private string ExpandPlaceholders(string template)
    {
        using FzfExpandedCommand expanded = expander.Expand(template, false, state);
        return expanded.Command;
    }

    // fzf's resizeWindows for the preview. Forcing shows the layout the threshold chooses even if hidden, and from then
    // on it is no longer hidden.
    private void LayOut(bool force)
    {
        isForced = force;
        FzfPreviewPlacement placement = force ? screen.LayOut(Unhidden(main.Spec), mayShow: true) : screen.LayOut(main.Spec, NeedsWindow);
        active = placement.UsesAlternative ? main.Alternative! : main;
        Height = placement.Height;
        if (force)
        {
            UnhideActive();
        }
    }

    // A layout of size 0 is not placed, so fzf leaves it hidden; an alternative it unhides whatever its size.
    private void UnhideActive()
    {
        if (active != main || active.Spec.Size.Value > 0)
        {
            active.Change(Unhidden);
        }
    }

    private static FzfPreviewWindowSpec Unhidden(FzfPreviewWindowSpec layout) =>
        layout with { Hidden = false, Alternative = layout.Alternative is null ? null : layout.Alternative with { Hidden = false } };
}
