using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>Something shown over the listing.</summary>
internal interface IPage
{
    /// <summary>Draws the page over what is there.</summary>
    /// <param name="screen">The frame.</param>
    void Draw(ScreenBuffer screen);

    /// <summary>Acts on a key that is for the page.</summary>
    /// <param name="key">The key.</param>
    void Press(KeyPress key);
}
