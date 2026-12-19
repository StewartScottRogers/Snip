using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Input;

/// <summary>
/// The key one character stands for, as fzf 0.76.0's light renderer reads a byte that does not start
/// an escape sequence (<c>GetChar</c> in <c>src/tui/light.go</c>): NUL is <c>ctrl-space</c>, 1 to 26 are
/// <c>ctrl-a</c> to <c>ctrl-z</c> except 8 (<c>ctrl-backspace</c>), 9 (<c>tab</c>) and 13 (<c>enter</c>),
/// 28 to 31 are <c>ctrl-\</c>, <c>ctrl-]</c>, <c>ctrl-^</c> and <c>ctrl-/</c>, 127 is <c>backspace</c>,
/// a space is <c>space</c> and anything else is the character itself.
/// </summary>
internal static class KeyOfCharacter
{
    private static readonly ParsedInput[] AsciiKeys = BuildAsciiKeys();

    /// <summary>The key <paramref name="character"/> stands for, with a length of one.</summary>
    public static ParsedInput Of(Rune character) =>
        character.Value < AsciiKeys.Length
            ? AsciiKeys[character.Value]
            : new ParsedInput(ParsedInputKind.Key, 1, Character: character);

    private static ParsedInput[] BuildAsciiKeys()
    {
        ParsedInput[] keys = new ParsedInput[128];
        for (int value = 0; value < keys.Length; value++)
        {
            keys[value] = new ParsedInput(ParsedInputKind.Key, 1, Character: new Rune(value));
        }

        for (int letter = 1; letter <= 26; letter++)
        {
            keys[letter] = Control(new Rune('a' + letter - 1));
        }

        keys[0] = ParsedInput.OfKey(1, FzfKey.Space, FzfKeyModifiers.Ctrl);
        keys[8] = ParsedInput.OfKey(1, FzfKey.Backspace, FzfKeyModifiers.Ctrl);
        keys[9] = ParsedInput.OfKey(1, FzfKey.Tab);
        keys[13] = ParsedInput.OfKey(1, FzfKey.Enter);
        keys[28] = Control(new Rune('\\'));
        keys[29] = Control(new Rune(']'));
        keys[30] = Control(new Rune('^'));
        keys[31] = Control(new Rune('/'));
        keys[' '] = ParsedInput.OfKey(1, FzfKey.Space);
        keys[127] = ParsedInput.OfKey(1, FzfKey.Backspace);
        return keys;
    }

    private static ParsedInput Control(Rune character) =>
        new(ParsedInputKind.Key, 1, FzfKey.Character, FzfKeyModifiers.Ctrl, character);
}
