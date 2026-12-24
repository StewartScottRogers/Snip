using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Devices;

/// <summary>
/// Keeps every key but those that quit from what is shown while the disks are read. gdu waits then and takes no key at all, so a mount that
/// does not answer holds it for good.
/// </summary>
internal sealed class DiskReadingPage : IPage
{
    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen)
    {
        // As in gdu, nothing shows that it waits.
    }

    /// <inheritdoc/>
    public bool Press(KeyPress key) => key.Kind != KeyKind.Interrupt && key.Character is not ('q' or 'Q');
}
