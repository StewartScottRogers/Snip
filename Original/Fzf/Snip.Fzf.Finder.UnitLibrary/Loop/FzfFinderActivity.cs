using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>The last thing the user did, which fzf 0.76.0 gives commands as <c>FZF_KEY</c> and <c>FZF_IDLE_TIME</c> (<c>lastKey</c> and <c>lastActivity</c>).</summary>
/// <param name="timeProvider">The clock.</param>
/// <param name="isWindows">Whether keys are named as on Windows.</param>
internal sealed class FzfFinderActivity(TimeProvider timeProvider, bool isWindows)
{
    private long lastActivity = timeProvider.GetTimestamp();

    /// <summary>Gets the last key or click, such as <c>ctrl-t</c>; empty before any.</summary>
    public string Key { get; private set; } = string.Empty;

    /// <summary>Gets how long ago it was.</summary>
    public TimeSpan IdleTime => timeProvider.GetElapsedTime(lastActivity);

    /// <summary>Notes what the terminal sent, unless it was not the user's doing (a resize).</summary>
    /// <param name="terminalEvent">The event.</param>
    public void Note(FzfTerminalEvent terminalEvent)
    {
        string? name = terminalEvent switch
        {
            FzfKeyEvent key => NameOf(key),
            FzfPasteEvent paste => FzfPastedKeys.Of(paste.Text).Select(NameOf).LastOrDefault(),
            FzfMouseEvent mouse => NameOf(mouse),
            _ => null,
        };
        if (name is not null)
        {
            Key = name;
            lastActivity = timeProvider.GetTimestamp();
        }
    }

    // fzf's MouseEvent.Name: a press has no name, and everything released that is not the left button is right-click.
    private static string NameOf(FzfMouseEvent mouse)
    {
        if (mouse.IsPressed && mouse.Button is not (FzfMouseButton.ScrollUp or FzfMouseButton.ScrollDown))
        {
            return string.Empty;
        }

        string held = PrefixOf(mouse.Modifiers, FzfKeyModifiers.Ctrl, "ctrl-") + PrefixOf(mouse.Modifiers, FzfKeyModifiers.Alt, "alt-") + PrefixOf(mouse.Modifiers, FzfKeyModifiers.Shift, "shift-");
        return held + (mouse.Button == FzfMouseButton.Left ? "click" : "right-click");
    }

    private static string PrefixOf(FzfKeyModifiers held, FzfKeyModifiers modifier, string prefix) => held.HasFlag(modifier) ? prefix : string.Empty;

    private string NameOf(FzfKeyEvent key) => FzfKeyTriggers.For(key, isWindows).Name;
}
