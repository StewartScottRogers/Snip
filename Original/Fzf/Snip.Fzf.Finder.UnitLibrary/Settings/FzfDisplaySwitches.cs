using Snip.Fzf.Actions.Display;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Render.ListAdvanced;

namespace Snip.Fzf.Finder.Settings;

/// <summary>The switches of <c>toggle-wrap</c>, <c>toggle-multi-line</c>, <c>toggle-hscroll</c> and the header actions, kept in the finder's look.</summary>
/// <param name="display">Holds the look, which is laid out and drawn again when it changes.</param>
internal sealed class FzfDisplaySwitches(FzfFinderDisplay display) : IFzfDisplaySettings
{
    /// <inheritdoc/>
    public bool IsWrapped
    {
        get => List.Wrap;
        set => List = List with { Wrap = value };
    }

    /// <inheritdoc/>
    public bool IsWrappedByWord
    {
        get => List.WrapAtWords;
        set => List = List with { WrapAtWords = value };
    }

    /// <inheritdoc/>
    public bool IsMultiLine
    {
        get => List.MultiLine;
        set => List = List with { MultiLine = value };
    }

    /// <inheritdoc/>
    public bool IsHorizontallyScrolled
    {
        get => List.List.HorizontalScroll;
        set => List = List with { List = List.List with { HorizontalScroll = value } };
    }

    /// <inheritdoc/>
    public bool IsHeaderShown
    {
        get => display.Look.Layout.HeaderVisible;
        set => display.Look = display.Look with { Layout = display.Look.Layout with { HeaderVisible = value } };
    }

    private FzfAdvancedListSettings List
    {
        get => display.Look.List;
        set => display.Look = display.Look with { List = value };
    }
}
