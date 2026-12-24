using System.Buffers;
using System.Text;

namespace Snip.Ripgrep.Searching;

/// <summary>Turns places in a line's text back into places in its bytes.</summary>
internal static class ByteOffsets
{
    /// <summary>
    /// The byte offset of each character of the text .NET decodes <paramref name="bytes"/> to, and of its end.
    /// </summary>
    /// <param name="bytes">The line's bytes. Any that are not UTF-8 decode to U+FFFF (<see cref="Matcher.SearchedText"/>).</param>
    /// <param name="textLength">The decoded text's length.</param>
    public static int[] Map(ReadOnlySpan<byte> bytes, int textLength)
    {
        int[] offsets = new int[textLength + 1];
        int character = 0;
        int position = 0;
        while (position < bytes.Length)
        {
            OperationStatus status = Rune.DecodeFromUtf8(bytes[position..], out Rune rune, out int length);
            int characters = status == OperationStatus.Done ? rune.Utf16SequenceLength : 1;
            offsets.AsSpan(character, characters).Fill(position);
            character += characters;
            position += length;
        }

        offsets[textLength] = bytes.Length;
        return offsets;
    }
}
