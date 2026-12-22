namespace Snip.Fzf.Terminal.Platform.Windows;

/// <summary>A Windows <c>KEY_EVENT_RECORD</c>, and which character it types.</summary>
/// <param name="IsDown">Whether the key went down, not up.</param>
/// <param name="RepeatCount">How many times the key was pressed.</param>
/// <param name="VirtualKey">The virtual key code; 0 for a character the console made without a key.</param>
/// <param name="Character">Its UTF-16 unit, or NUL when it has none.</param>
/// <param name="IsControlHeld">Whether a Ctrl key was held.</param>
internal readonly record struct ConsoleKeyRecord(bool IsDown, int RepeatCount, int VirtualKey, char Character, bool IsControlHeld)
{
    private const int NoKey = 0;
    private const int AltKey = 0x12;
    private const int SpaceKey = 0x20;
    private const int DigitTwoKey = 0x32;

    /// <summary>
    /// Whether the record types <see cref="Character"/>: a key going down does, and so does Alt going up with the
    /// character its number pad code named, which is how a console passes on characters no key has (measured on
    /// Windows 11 with an emoji: two such records, one for each surrogate).
    /// </summary>
    public bool TypesCharacter => Character == '\0' ? TypesNul : IsDown || VirtualKey == AltKey;

    /// <summary>
    /// Whether the record types a NUL (ctrl-space, ctrl-@) and is not a key with no character, such as Shift. The
    /// same measurement gave no key, or Ctrl and 2, for a NUL byte.
    /// </summary>
    private bool TypesNul => IsDown && (VirtualKey == NoKey || (IsControlHeld && VirtualKey is SpaceKey or DigitTwoKey));
}
