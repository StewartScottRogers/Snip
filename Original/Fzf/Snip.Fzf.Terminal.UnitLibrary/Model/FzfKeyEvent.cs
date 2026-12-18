using System.Text;

namespace Snip.Fzf.Terminal.Model;

/// <summary>A key press, with its modifiers and the bytes the terminal sent for it.</summary>
/// <param name="Key">The key.</param>
/// <param name="Modifiers">The modifiers held with it.</param>
/// <param name="Character">The character of a <see cref="FzfKey.Character"/> key (lower case for <c>ctrl-</c> a letter); null for every other key.</param>
/// <param name="Bytes">The bytes the terminal sent, as they came.</param>
public sealed record FzfKeyEvent(FzfKey Key, FzfKeyModifiers Modifiers, Rune? Character, IReadOnlyList<byte> Bytes) : FzfTerminalEvent
{
    /// <summary>Whether <paramref name="other"/> is the same key, modifiers, character and bytes.</summary>
    /// <param name="other">The event to compare with.</param>
    /// <returns>True when every part, the bytes compared one by one, is equal.</returns>
    public bool Equals(FzfKeyEvent? other) =>
        other is not null && IsSameKey(other) && Bytes.SequenceEqual(other.Bytes);

    /// <summary>A hash of the key, modifiers and character; equal events give equal hashes.</summary>
    /// <returns>The hash.</returns>
    public override int GetHashCode() => HashCode.Combine(Key, Modifiers, Character, Bytes.Count);

    private bool IsSameKey(FzfKeyEvent other) =>
        Key == other.Key && Modifiers == other.Modifiers && EqualityComparer<Rune?>.Default.Equals(Character, other.Character);
}
