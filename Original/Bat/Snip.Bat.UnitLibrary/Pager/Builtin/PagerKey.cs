using System.Text;

namespace Snip.Bat.Pager.Builtin;

/// <summary>A key or wheel turn the builtin pager tells apart.</summary>
internal enum PagerKeyCode
{
    /// <summary>A typed character.</summary>
    Character,

    /// <summary>Ctrl with a letter.</summary>
    Control,

    /// <summary>Enter.</summary>
    Enter,

    /// <summary>Esc.</summary>
    Escape,

    /// <summary>Backspace.</summary>
    Backspace,

    /// <summary>Delete.</summary>
    Delete,

    /// <summary>Up arrow.</summary>
    Up,

    /// <summary>Down arrow.</summary>
    Down,

    /// <summary>Left arrow.</summary>
    Left,

    /// <summary>Right arrow.</summary>
    Right,

    /// <summary>Ctrl with the left arrow.</summary>
    ControlLeft,

    /// <summary>Ctrl with the right arrow.</summary>
    ControlRight,

    /// <summary>Home.</summary>
    Home,

    /// <summary>End.</summary>
    End,

    /// <summary>Page Up.</summary>
    PageUp,

    /// <summary>Page Down.</summary>
    PageDown,

    /// <summary>The mouse wheel turned away from the user.</summary>
    WheelUp,

    /// <summary>The mouse wheel turned towards the user.</summary>
    WheelDown,

    /// <summary>Anything else, which no key binding takes.</summary>
    Other,
}

/// <summary>One key press.</summary>
/// <param name="Code">Which key.</param>
/// <param name="Character">The character typed, or the letter held with Ctrl.</param>
internal readonly record struct PagerKey(PagerKeyCode Code, Rune Character = default)
{
    /// <summary>A typed character.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The key.</returns>
    public static PagerKey Typed(char character) => new(PagerKeyCode.Character, new Rune(character));

    /// <summary>Ctrl with a letter.</summary>
    /// <param name="letter">The letter, lower case.</param>
    /// <returns>The key.</returns>
    public static PagerKey Ctrl(char letter) => new(PagerKeyCode.Control, new Rune(letter));
}
