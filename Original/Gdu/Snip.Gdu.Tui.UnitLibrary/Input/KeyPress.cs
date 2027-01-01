namespace Snip.Gdu.Tui.Input;

/// <summary>One key pressed, or one report of the mouse.</summary>
/// <param name="Kind">Which key.</param>
/// <param name="Character">The character of a <see cref="KeyKind.Character"/> key, otherwise NUL.</param>
/// <param name="Mouse">The report of a <see cref="KeyKind.Mouse"/>.</param>
internal readonly record struct KeyPress(KeyKind Kind, char Character = '\0', MouseReport Mouse = default)
{
    /// <summary>A character key.</summary>
    /// <param name="character">The character typed.</param>
    public static KeyPress Typed(char character) => new(KeyKind.Character, character);
}
