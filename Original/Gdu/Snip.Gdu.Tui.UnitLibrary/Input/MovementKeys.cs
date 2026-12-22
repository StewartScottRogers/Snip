namespace Snip.Gdu.Tui.Input;

/// <summary>The keys that move, which tview's table and text share.</summary>
internal static class MovementKeys
{
    private static readonly Dictionary<KeyPress, Movement> Movements = new()
    {
        [new KeyPress(KeyKind.Up)] = Movement.Up,
        [KeyPress.Typed('k')] = Movement.Up,
        [new KeyPress(KeyKind.Down)] = Movement.Down,
        [KeyPress.Typed('j')] = Movement.Down,
        [new KeyPress(KeyKind.PageUp)] = Movement.PageUp,
        [new KeyPress(KeyKind.PageDown)] = Movement.PageDown,
        [new KeyPress(KeyKind.Home)] = Movement.First,
        [KeyPress.Typed('g')] = Movement.First,
        [new KeyPress(KeyKind.End)] = Movement.Last,
        [KeyPress.Typed('G')] = Movement.Last,
    };

    /// <summary>Where a key moves.</summary>
    /// <param name="key">The key.</param>
    public static Movement Of(KeyPress key) => Movements.GetValueOrDefault(key);
}
