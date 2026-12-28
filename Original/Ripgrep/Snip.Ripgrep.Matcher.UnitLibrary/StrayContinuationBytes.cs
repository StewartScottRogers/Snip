using System.Buffers;
using System.Text;
using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// The stray continuation bytes that ripgrep's word boundaries read past. Before a place, the regex crate goes back over at most four bytes to one
/// that may start a character and takes the character that starts there, so that in <c>a</c> followed by 0x80 the byte before the place
/// after 0x80 is the <c>a</c>. .NET's strings hold no bytes, so each such stray byte is a mark that says whether that character is one of words.
/// </summary>
internal static class StrayContinuationBytes
{
    /// <summary>Stands for a stray byte behind a character of words. Unicode keeps it for uses such as this.</summary>
    public const char AfterWord = '\uFDD0';

    /// <summary>Stands for a stray byte behind any other character. Unicode keeps it for uses such as this.</summary>
    public const char AfterOther = '\uFDD1';

    private const int BytesLookedBack = 4;

    /// <summary>Gives the text with the stray bytes marked that a boundary reads past; null when there are none.</summary>
    /// <param name="bytes">The bytes, not all of them UTF-8.</param>
    /// <param name="characters">The text they were decoded to, with one character for each run of broken bytes.</param>
    public static string? Mark(ReadOnlySpan<byte> bytes, string characters)
    {
        char[]? marked = null;
        int place = 0;
        int length = 0;
        char mark = AfterOther;
        while (!bytes.IsEmpty)
        {
            OperationStatus status = Rune.DecodeFromUtf8(bytes, out Rune character, out int consumed);
            if (status == OperationStatus.Done)
            {
                length = consumed;
                mark = UnicodeSets.Perl('w', isUnicode: true).Contains(character.Value) ? AfterWord : AfterOther;
                place += character.Utf16SequenceLength;
            }
            else
            {
                length = IsReadPast(bytes[0], consumed, length) ? length + 1 : 0;
                if (length > 0)
                {
                    (marked ??= characters.ToCharArray())[place] = mark;
                }

                place++;
            }

            bytes = bytes[consumed..];
        }

        return marked is null ? null : new string(marked);
    }

    // Whether one broken byte is a continuation that still has the character's first byte within the bytes looked back over.
    private static bool IsReadPast(byte first, int consumed, int lengthSoFar) =>
        consumed == 1 && (first & 0xC0) == 0x80 && lengthSoFar > 0 && lengthSoFar < BytesLookedBack;
}
