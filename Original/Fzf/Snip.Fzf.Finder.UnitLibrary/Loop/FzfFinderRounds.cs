using System.Text;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// What the finder does with each thing its queue brings, translated from the body of fzf 0.76.0's <c>Terminal.Loop</c>
/// (<c>src/terminal.go</c>, MIT): keys and events run what they are bound to, and after each round the finder raises
/// <c>focus</c>, searches again when it must, and marks the screen to be drawn.
/// </summary>
/// <param name="session">The finder's state.</param>
internal sealed partial class FzfFinderRounds(FzfFinderSession session)
{
    /// <summary>fzf's <c>maxFocusEvents</c>: a <c>focus</c> binding that moves the cursor raises it again, but not for ever.</summary>
    private const int MostFocusEvents = 10000;

    private (int Major, int Index)? focused;

    /// <summary>Handles what the terminal sent, unless a part does.</summary>
    /// <param name="terminalEvent">The event.</param>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when the event is handled.</returns>
    public async ValueTask HandleAsync(FzfTerminalEvent terminalEvent, CancellationToken cancellationToken)
    {
        session.Activity.Note(terminalEvent);

        // While wait waits, fzf drops the mouse; the dispatcher drops the keys.
        if (terminalEvent is FzfMouseEvent && session.Dispatcher.IsWaitingForSearch)
        {
            return;
        }

        if (await IsHandledByPartAsync(terminalEvent, cancellationToken))
        {
            await FinishAsync(cancellationToken);
            return;
        }

        await HandleItselfAsync(terminalEvent, cancellationToken);
    }

    /// <summary>Raises finder events that happened together: their actions run as one list, in order.</summary>
    /// <param name="events">The events; those bound to nothing are left out.</param>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when the actions have run.</returns>
    public async ValueTask RaiseAsync(IEnumerable<FzfBindingTrigger> events, CancellationToken cancellationToken)
    {
        List<FzfBindingTrigger> bound = [.. events.Where(session.Dispatcher.Keymap.IsBound)];
        if (bound.Count > 0)
        {
            await LeaveJumpModeAsync(cancellationToken);
            session.Query.PressedCharacter = default;
            await RunAsync(bound, cancellationToken);
        }

        await FinishAsync(cancellationToken);
    }

    /// <summary>Handles a timer. As in fzf, one that fires in jump mode ends it like any key that is no label, and does nothing else.</summary>
    /// <param name="timer">The <c>every(N)</c> trigger.</param>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when the actions have run.</returns>
    public ValueTask TickAsync(FzfBindingTrigger timer, CancellationToken cancellationToken) =>
        session.Jump.Mode == FzfJumpMode.Disabled ? RaiseAsync([timer], cancellationToken) : LandAsync(null, cancellationToken);

    /// <summary>Follows a round a part dispatched itself: an <c>--expect</c> key accepts.</summary>
    /// <param name="outcome">How the round ended.</param>
    /// <param name="trigger">What was dispatched.</param>
    public void Follow(FzfDispatchOutcome outcome, FzfBindingTrigger trigger)
    {
        if (outcome == FzfDispatchOutcome.ExpectedKey)
        {
            Accept(session.Bindings.ExpectedKeys.First(key => key.Trigger == trigger).Spelling);
        }
    }

    /// <summary>Ends a round: raises <c>focus</c> when the cursor is on another item, searches when the round changed what to search, and has the screen drawn.</summary>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when all is done.</returns>
    public async ValueTask FinishAsync(CancellationToken cancellationToken)
    {
        session.Display.IsDrawPending = true;
        for (int count = 0; count < MostFocusEvents && !session.Ending.IsRequested && IsFocusMoved(); count++)
        {
            await RunAsync([FzfTriggerEvents.Focus], cancellationToken);
        }

        if (session.Selection.Results.Count == 0)
        {
            session.Jump.Mode = FzfJumpMode.Disabled;
        }

        session.Search.SearchIfChanged();
        foreach (FzfFinderPart part in session.Request.Parts)
        {
            await part.AfterRoundAsync(cancellationToken);
        }
    }

    private async ValueTask HandleItselfAsync(FzfTerminalEvent terminalEvent, CancellationToken cancellationToken)
    {
        switch (terminalEvent)
        {
            case FzfKeyEvent key:
                await PressAsync(key, cancellationToken);
                break;
            case FzfPasteEvent paste:
                await PasteAsync(paste.Text, cancellationToken);
                break;
            case FzfResizeEvent resize:
                await ResizeAsync(resize.Size, cancellationToken);
                break;
            case FzfMouseEvent when session.Jump.Mode != FzfJumpMode.Disabled:
                // As any key that is no label, the mouse ends jump mode and does nothing else.
                await LandAsync(null, cancellationToken);
                break;
        }
    }

    private async ValueTask<bool> IsHandledByPartAsync(FzfTerminalEvent terminalEvent, CancellationToken cancellationToken)
    {
        foreach (FzfFinderPart part in session.Request.Parts)
        {
            if (await part.HandleAsync(terminalEvent, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    // fzf redraws first and raises resize after.
    private ValueTask ResizeAsync(TerminalSize terminal, CancellationToken cancellationToken)
    {
        session.Display.Fit(terminal);
        session.Screen.Invalidate();
        session.Work.Post(token => RaiseAsync([FzfTriggerEvents.Resize], token));
        return FinishAsync(cancellationToken);
    }

    private async ValueTask PressAsync(FzfKeyEvent key, CancellationToken cancellationToken)
    {
        FzfBindingTrigger trigger = FzfKeyTriggers.For(key, session.Request.IsWindows);
        if (session.Jump.Mode != FzfJumpMode.Disabled && !session.Dispatcher.Keymap.IsExpected(trigger))
        {
            await LandAsync(FzfKeyTriggers.TypedCharacter(trigger), cancellationToken);
            return;
        }

        session.Query.PressedCharacter = CharacterOf(key);
        await RunAsync([trigger], cancellationToken);
        await FinishAsync(cancellationToken);
    }

    // The whole paste is one round, so change is raised once, after its last character.
    private async ValueTask PasteAsync(string text, CancellationToken cancellationToken)
    {
        if (!session.Selection.IsTrackBlocked && !session.Dispatcher.IsWaitingForSearch)
        {
            await LeaveJumpModeAsync(cancellationToken);
            await session.Dispatcher.DispatchBackgroundResultAsync(token => TypeAsync(text, token), cancellationToken);
        }

        await FinishAsync(cancellationToken);
    }

    private async ValueTask<FzfActionResult> TypeAsync(string text, CancellationToken cancellationToken)
    {
        FzfActionResult result = FzfActionResult.Continue;
        using IEnumerator<FzfKeyEvent> keys = FzfPastedKeys.Of(text).GetEnumerator();
        while (result == FzfActionResult.Continue && keys.MoveNext())
        {
            FzfBindingTrigger trigger = FzfKeyTriggers.For(keys.Current, session.Request.IsWindows);
            session.Query.PressedCharacter = CharacterOf(keys.Current);
            result = await session.Dispatcher.RunAsync(ActionsFor(trigger), cancellationToken);

            // fzf cuts the query after every pasted character, which a pasted Backspace shows.
            session.Query.TruncateQuery();
        }

        return result;
    }

    private IReadOnlyList<FzfBoundAction> ActionsFor(FzfBindingTrigger trigger)
    {
        IReadOnlyList<FzfBoundAction> bound = session.Dispatcher.Keymap.ActionsFor(trigger);
        return bound.Count == 0 && FzfKeyTriggers.TypedCharacter(trigger) is string typed
            ? [new FzfBoundAction("put", typed, FzfActionArgumentForm.Delimited)]
            : bound;
    }

    private async ValueTask LandAsync(string? typed, CancellationToken cancellationToken)
    {
        Rune? character = typed is null ? null : Rune.GetRuneAt(typed, 0);
        FzfMovementSettings settings = session.Services.Get<FzfMovementSettings>();
        FzfJumpLanding landing = session.Jump.Land(character, settings, session.Selection, session.Display);
        await RaiseAsync([landing == FzfJumpLanding.Cancelled ? FzfTriggerEvents.JumpCancel : FzfTriggerEvents.Jump], cancellationToken);
        if (landing == FzfJumpLanding.JumpedToAccept)
        {
            Accept(pressedKey: null);
        }
    }

    private async ValueTask LeaveJumpModeAsync(CancellationToken cancellationToken)
    {
        if (session.Jump.Mode != FzfJumpMode.Disabled)
        {
            session.Jump.Mode = FzfJumpMode.Disabled;
            await RaiseAsync([FzfTriggerEvents.JumpCancel], cancellationToken);
        }
    }

    private async ValueTask RunAsync(IReadOnlyList<FzfBindingTrigger> triggers, CancellationToken cancellationToken) =>
        Follow(await session.Dispatcher.DispatchAsync(triggers, cancellationToken), triggers[^1]);

    private void Accept(string? pressedKey) =>
        session.Ending.RequestExit(FzfExitRequest.Accept(session.Selection, session.Query.Query, pressedKey));

    private bool IsFocusMoved()
    {
        if (session.Selection.IsTrackBlocked || !session.Dispatcher.Keymap.IsBound(FzfTriggerEvents.Focus))
        {
            return false;
        }

        (int Major, int Index)? before = focused;
        focused = ItemUnderCursor();
        return !Nullable.Equals(focused, before);
    }

    private (int Major, int Index)? ItemUnderCursor() =>
        session.Selection.Current is { } current ? (session.Selection.Results.Revision.Major, current.Index) : null;

    private static Rune CharacterOf(FzfKeyEvent key) =>
        key.Modifiers == FzfKeyModifiers.Ctrl ? default : key.Character ?? default;
}
