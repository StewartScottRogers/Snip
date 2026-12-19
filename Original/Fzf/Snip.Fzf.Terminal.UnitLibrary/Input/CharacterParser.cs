using System.Buffers;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Input;

/// <summary>
/// The key of bytes that do not start with Escape: one UTF-8 character, read as <see cref="KeyOfCharacter"/>
/// names it. As in fzf 0.76.0's <c>GetChar</c>, a byte that is not valid UTF-8, or the character U+FFFD that
/// Go cannot tell from one, is the <see cref="FzfKey.Escape"/> key, one byte at a time.
/// </summary>
internal static class CharacterParser
{
    /// <summary>The key at the start of <paramref name="buffer"/>, or null when it ends before the character does.</summary>
    public static ParsedInput? Parse(ReadOnlySpan<byte> buffer)
    {
        OperationStatus status = Rune.DecodeFromUtf8(buffer, out Rune character, out int size);
        if (status == OperationStatus.NeedMoreData)
        {
            return null;
        }

        return status == OperationStatus.Done && character != Rune.ReplacementChar
            ? ParsedInput.OfCharacter(size, character)
            : InvalidByte;
    }

    /// <summary>One byte that is not a character, which fzf reads as Escape.</summary>
    public static ParsedInput InvalidByte => ParsedInput.OfKey(1, FzfKey.Escape);
}
