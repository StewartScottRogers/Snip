using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>Something shown over the listing. It is drawn anew for each frame, so it may show what has changed since.</summary>
internal interface IPage
{
    /// <summary>Draws the page over what is there.</summary>
    /// <param name="screen">The frame.</param>
    void Draw(ScreenBuffer screen);

    /// <summary>Acts on a key.</summary>
    /// <param name="key">The key; Ctrl+Z is never given to a page.</param>
    /// <returns>
    /// Whether the key was the page's. One that was not goes to the page below, and at last to the listing. Taking
    /// Ctrl+C (<see cref="KeyKind.Interrupt"/>) lets it end the UI at once, as gdu does over a question or a text field.
    /// </returns>
    bool Press(KeyPress key);
}
