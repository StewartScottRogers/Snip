using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>Opens dialogs in a colour of their own, or with text in several styles, which <see cref="TuiSession.Ask"/> does not offer.</summary>
internal static class DeletionDialogs
{
    /// <summary>Shows a dialog that has the keys to itself until it is answered.</summary>
    /// <param name="session">The UI.</param>
    /// <param name="background">The colour inside its border.</param>
    /// <param name="text">The text.</param>
    /// <param name="buttons">The buttons, the first one chosen.</param>
    /// <param name="onAnswered">Given the index of the button pressed, or -1 for Escape, once the dialog is gone.</param>
    public static void OpenDialog(this TuiSession session, TerminalColour background, string text, IReadOnlyList<string> buttons, Action<int> onAnswered) =>
        session.OpenDialog(background, ButtonDialog.LinesOf(text, background), buttons, onAnswered);

    /// <summary>Shows a dialog with text in styles of its own that has the keys to itself until it is answered.</summary>
    /// <param name="session">The UI.</param>
    /// <param name="background">The colour inside its border.</param>
    /// <param name="lines">The text's lines, wrapped where they are too long.</param>
    /// <param name="buttons">The buttons, the first one chosen.</param>
    /// <param name="onAnswered">Given the index of the button pressed, or -1 for Escape, once the dialog is gone.</param>
    public static void OpenDialog(this TuiSession session, TerminalColour background, IReadOnlyList<StyledText> lines, IReadOnlyList<string> buttons, Action<int> onAnswered)
    {
        ButtonDialog? dialog = null;
        dialog = new ButtonDialog(session.Theme, background, lines, buttons, answer =>
        {
            session.ClosePage(dialog!);
            onAnswered(answer);
        });
        session.OpenPage(dialog);
    }

    /// <summary>What a dialog's answer does when it has nothing to decide.</summary>
    /// <param name="answer">Ignored.</param>
    public static void DoNothing(int answer)
    {
    }
}
