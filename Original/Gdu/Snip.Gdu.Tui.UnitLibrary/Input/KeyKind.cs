namespace Snip.Gdu.Tui.Input;

/// <summary>The keys the UI knows.</summary>
internal enum KeyKind
{
    /// <summary>A character typed without Ctrl or Alt.</summary>
    Character,

    /// <summary>Up arrow.</summary>
    Up,

    /// <summary>Down arrow.</summary>
    Down,

    /// <summary>Left arrow.</summary>
    Left,

    /// <summary>Right arrow.</summary>
    Right,

    /// <summary>Home.</summary>
    Home,

    /// <summary>End.</summary>
    End,

    /// <summary>Page up, or Ctrl+B.</summary>
    PageUp,

    /// <summary>Page down, or Ctrl+F.</summary>
    PageDown,

    /// <summary>Enter.</summary>
    Enter,

    /// <summary>Tab.</summary>
    Tab,

    /// <summary>Shift+Tab.</summary>
    BackTab,

    /// <summary>Escape.</summary>
    Escape,

    /// <summary>Ctrl+C.</summary>
    Interrupt,

    /// <summary>Ctrl+Z.</summary>
    Suspend,

    /// <summary>Backspace, or Ctrl+H.</summary>
    Backspace,

    /// <summary>Delete, or Ctrl+D.</summary>
    Delete,

    /// <summary>Ctrl+A.</summary>
    LineStart,

    /// <summary>Ctrl+E.</summary>
    LineEnd,

    /// <summary>Ctrl+K.</summary>
    DeleteToLineEnd,

    /// <summary>Ctrl+U.</summary>
    DeleteLine,

    /// <summary>Ctrl+W.</summary>
    DeleteWordBefore,

    /// <summary>No key: a mouse report (<see cref="KeyPress.Mouse"/>).</summary>
    Mouse,
}
