namespace Snip.Gdu.Tui.Input;

/// <summary>What the UI acts on of what a mouse does, as tview names it.</summary>
internal enum MouseAction
{
    /// <summary>The left button went down.</summary>
    LeftDown,

    /// <summary>A button was pressed and let go on one cell by the left button, the first time.</summary>
    LeftClick,

    /// <summary>The left button was let go on the cell it was pressed on, within half a second of the click before.</summary>
    LeftDoubleClick,

    /// <summary>The wheel turned up.</summary>
    WheelUp,

    /// <summary>The wheel turned down.</summary>
    WheelDown,
}
