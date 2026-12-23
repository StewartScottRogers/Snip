using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Input;

/// <summary>What the first bytes of the input buffer decode to, and how many bytes that takes.</summary>
/// <param name="Kind">What was decoded.</param>
/// <param name="Length">How many bytes it takes from the front of the buffer.</param>
/// <param name="Key">The key, when <paramref name="Kind"/> is <see cref="ParsedInputKind.Key"/>.</param>
/// <param name="Modifiers">The key's modifiers.</param>
/// <param name="Character">The character of a <see cref="FzfKey.Character"/> key.</param>
/// <param name="Event">The event, when <paramref name="Kind"/> is <see cref="ParsedInputKind.Event"/>.</param>
internal readonly record struct ParsedInput(
    ParsedInputKind Kind,
    int Length,
    FzfKey Key = FzfKey.Character,
    FzfKeyModifiers Modifiers = FzfKeyModifiers.None,
    Rune? Character = null,
    FzfTerminalEvent? Event = null)
{
    /// <summary>Whether the bytes are dropped without an event, as fzf's <c>Invalid</c>.</summary>
    public bool IsIgnored => Kind == ParsedInputKind.Ignored;

    /// <summary>Bytes fzf reads and drops.</summary>
    public static ParsedInput Ignored(int length) => new(ParsedInputKind.Ignored, length);

    /// <summary>A key without a character.</summary>
    public static ParsedInput OfKey(int length, FzfKey key, FzfKeyModifiers modifiers = FzfKeyModifiers.None) =>
        new(ParsedInputKind.Key, length, key, modifiers);

    /// <summary>A key read from one character, as <see cref="KeyOfCharacter"/> names it.</summary>
    public static ParsedInput OfCharacter(int length, Rune character, FzfKeyModifiers extraModifiers = FzfKeyModifiers.None)
    {
        ParsedInput key = KeyOfCharacter.Of(character);
        return key with { Length = length, Modifiers = key.Modifiers | extraModifiers };
    }

    /// <summary>A mouse, paste or terminal reply event.</summary>
    public static ParsedInput OfEvent(int length, FzfTerminalEvent terminalEvent) =>
        new(ParsedInputKind.Event, length, Event: terminalEvent);

    /// <summary>The start (<c>ESC[200~</c>) or end (<c>ESC[201~</c>) of a bracketed paste.</summary>
    public static ParsedInput OfPasteBracket(bool isBegin) =>
        new(isBegin ? ParsedInputKind.PasteBegin : ParsedInputKind.PasteEnd, 6);

    /// <summary>The terminal event for these bytes, or null when they are dropped.</summary>
    /// <param name="bytes">The bytes taken, which a key event keeps.</param>
    public FzfTerminalEvent? ToEvent(ReadOnlySpan<byte> bytes) => Kind switch
    {
        ParsedInputKind.Key => new FzfKeyEvent(Key, Modifiers, Character, bytes.ToArray()),
        ParsedInputKind.Event => Event,
        _ => null,
    };
}
