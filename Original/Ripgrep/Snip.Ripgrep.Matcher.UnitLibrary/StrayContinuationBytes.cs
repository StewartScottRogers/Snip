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
        Reading last = new(0, AfterOther, 0, IsStray: false);
        while (!bytes.IsEmpty)
        {
            last = ReadNext(bytes, last, out int consumed);
            if (last.IsStray)
            {
                (marked ??= characters.ToCharArray())[place] = last.Mark;
            }

            place += last.Width;
            bytes = bytes[consumed..];
        }

        return marked is null ? null : new string(marked);
    }

    // Reads one character, or one run of broken bytes, behind what was read last.
    private static Reading ReadNext(ReadOnlySpan<byte> bytes, Reading last, out int consumed)
    {
        if (Rune.DecodeFromUtf8(bytes, out Rune character, out consumed) == OperationStatus.Done)
        {
            return new Reading(consumed, MarkBehind(character), character.Utf16SequenceLength, IsStray: false);
        }

        int length = LengthReadPast(bytes[0], consumed, last.Length);
        return new Reading(length, last.Mark, 1, length > 0);
    }

    // What stands for a stray byte behind a character.
    private static char MarkBehind(Rune character) => UnicodeSets.Perl('w', isUnicode: true).Contains(character.Value) ? AfterWord : AfterOther;

    // How far the bytes looked back over reach once one broken byte is read past; none unless it is a continuation that still has the
    // character's first byte within them.
    private static int LengthReadPast(byte first, int consumed, int lengthSoFar) =>
        consumed == 1 && (first & 0xC0) == 0x80 && lengthSoFar > 0 && lengthSoFar < BytesLookedBack ? lengthSoFar + 1 : 0;

    // How far the bytes looked back over reach, what stands for a stray byte there, how many characters of the text this reading is and whether it is one.
    private readonly record struct Reading(int Length, char Mark, int Width, bool IsStray);
}
