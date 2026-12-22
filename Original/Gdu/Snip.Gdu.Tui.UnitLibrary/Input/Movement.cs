namespace Snip.Gdu.Tui.Input;

/// <summary>Where a key moves a selection or a text.</summary>
internal enum Movement
{
    /// <summary>Nowhere: the key is not a movement.</summary>
    None,

    /// <summary>One row up.</summary>
    Up,

    /// <summary>One row down.</summary>
    Down,

    /// <summary>One page up.</summary>
    PageUp,

    /// <summary>One page down.</summary>
    PageDown,

    /// <summary>To the first row.</summary>
    First,

    /// <summary>To the last row.</summary>
    Last,
}
