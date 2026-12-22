using System.Buffers;
using System.Text;
using System.Text.Unicode;

namespace Snip.Fzf.Filter;

/// <summary>
/// Reads a record's bytes as text the way Go does: each byte that is not part of valid UTF-8 is one U+FFFD, where .NET's own
/// decoder gives one for a whole truncated sequence, which would change what the query matches and how long the text ranks.
/// </summary>
internal static class FzfRecordText
{
    // An invalid byte 0x80 to 0xFF stands as the lone low surrogate U+DC80 to U+DCFF, which valid UTF-8 never decodes to.
    private const char ReversibleBase = '\uDC00';

    /// <summary>Decodes a record, each invalid byte as U+FFFD: the text fzf matches.</summary>
    /// <param name="record">The record's bytes.</param>
    /// <returns>The text.</returns>
    public static string Decode(ReadOnlySpan<byte> record) => Decode(record, static _ => '\uFFFD');

    /// <summary>Edits a record's text and gives its bytes back, with the invalid bytes the edit kept as they were.</summary>
    /// <param name="record">The record's bytes.</param>
    /// <param name="edit">The edit; it may only remove whole characters.</param>
    /// <returns>The edited record's bytes.</returns>
    public static byte[] Edit(ReadOnlySpan<byte> record, Func<string, string> edit) =>
        Encode(edit(Decode(record, static invalid => (char)(ReversibleBase + invalid))));

    private static string Decode(ReadOnlySpan<byte> record, Func<byte, char> invalidByte)
    {
        if (Utf8.IsValid(record))
        {
            return Encoding.UTF8.GetString(record);
        }

        StringBuilder text = new(record.Length);
        ReadOnlySpan<byte> rest = record;
        while (!rest.IsEmpty)
        {
            bool valid = Rune.DecodeFromUtf8(rest, out Rune rune, out int length) == OperationStatus.Done;
            _ = valid ? text.Append(rune) : text.Append(invalidByte(rest[0]));
            rest = rest[(valid ? length : 1)..];
        }

        return text.ToString();
    }

    private static byte[] Encode(string text)
    {
        using MemoryStream bytes = new(text.Length);
        for (int index = 0; index < text.Length; index++)
        {
            if (char.IsLowSurrogate(text[index]))
            {
                bytes.WriteByte((byte)(text[index] - ReversibleBase));
                continue;
            }

            int length = char.IsHighSurrogate(text[index]) ? 2 : 1;
            bytes.Write(Encoding.UTF8.GetBytes(text, index, length));
            index += length - 1;
        }

        return bytes.ToArray();
    }
}
