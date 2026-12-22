using System.Collections.Frozen;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Turns pasted text into the keys that type it, since fzf 0.76.0 handles a paste key by key: a pasted line end is Enter.</summary>
internal static class FzfPastedKeys
{
    private const int LastCtrlLetter = 26;
    private const int LetterOffset = 0x60;

    private static readonly FrozenDictionary<int, FzfKey> NamedKeys = new Dictionary<int, FzfKey>
    {
        [0x00] = FzfKey.Escape,
        ['\t'] = FzfKey.Tab,
        ['\r'] = FzfKey.Enter,
        [0x1b] = FzfKey.Escape,
        [0x1c] = FzfKey.Escape,
        [0x1d] = FzfKey.Escape,
        [0x1e] = FzfKey.Escape,
        [0x1f] = FzfKey.Escape,
        [0x7f] = FzfKey.Backspace,
    }.ToFrozenDictionary();

    /// <summary>The keys that type a text.</summary>
    /// <param name="text">The pasted text.</param>
    /// <returns>One key per character.</returns>
    public static IEnumerable<FzfKeyEvent> Of(string text) => text.EnumerateRunes().Select(KeyOf);

    private static FzfKeyEvent KeyOf(Rune character)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(character.ToString());
        if (NamedKeys.TryGetValue(character.Value, out FzfKey named))
        {
            return new FzfKeyEvent(named, FzfKeyModifiers.None, null, bytes);
        }

        return character.Value <= LastCtrlLetter
            ? new FzfKeyEvent(FzfKey.Character, FzfKeyModifiers.Ctrl, new Rune(character.Value + LetterOffset), bytes)
            : new FzfKeyEvent(FzfKey.Character, FzfKeyModifiers.None, character, bytes);
    }
}
