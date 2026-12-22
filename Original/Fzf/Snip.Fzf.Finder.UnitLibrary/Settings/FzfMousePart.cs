using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Mouse;
using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Settings;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Editing;
using Snip.Fzf.Terminal.Model;

[assembly: FzfFinderPart<FzfMousePart>]

namespace Snip.Fzf.Finder.Settings;

/// <summary>Gives mouse events to <see cref="FzfMouseHandler"/>, their rows counted from the finder's first.</summary>
internal sealed class FzfMousePart : FzfFinderPart
{
    private FzfFinderSession session = null!;
    private FzfMouseHandler handler = null!;

    /// <inheritdoc/>
    public override void Attach(FzfFinderSession session)
    {
        this.session = session;
        session.Services.Provide<IFzfMouseScreen>(new FzfMouseScreen(session));
        session.Services.Provide(new FzfSectionClicks());
        handler = new FzfMouseHandler(session.Services, !session.Options.InteractiveSettings.ContainsKey("no-mouse"), session.Request.TimeProvider);
    }

    /// <inheritdoc/>
    public override async ValueTask<bool> HandleAsync(FzfTerminalEvent terminalEvent, CancellationToken cancellationToken)
    {
        if (terminalEvent is not FzfMouseEvent mouse)
        {
            return false;
        }

        if (!await session.Screen.FindTopRowAsync(session.Reader, cancellationToken))
        {
            return true;
        }

        // In jump mode the finder ends the mode instead.
        if (session.Jump.Mode != FzfJumpMode.Disabled)
        {
            return false;
        }

        session.Query.PressedCharacter = default;
        FzfDispatchOutcome outcome = await handler.HandleAsync(mouse with { Row = mouse.Row - session.Screen.TopRow!.Value }, cancellationToken);
        session.Rounds.Follow(outcome, FzfBindingTrigger.Key("double-click"));
        FzfListConstraint.Apply(session.Selection, session.Display, session.Services.Get<FzfMovementSettings>().ScrollOff);
        return true;
    }
}
