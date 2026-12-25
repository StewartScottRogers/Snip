using System.Text;

namespace Snip.UnixPaths;

/// <summary>
/// Text that stands for the bytes of a path on Linux and macOS, where a name is any bytes but <c>/</c> and NUL (ADR-0297).
/// A byte that is no part of a valid UTF-8 character is held as the lone surrogate 0xDC00 above it, U+DC80 to U+DCFF, so two
/// names of different bytes never read as the same text, and the text gives back the bytes it came from.
/// </summary>
public static class PathBytes
{
    private const int EscapeBase = 0xDC00;

    /// <summary>Reads bytes as text.</summary>
    /// <param name="bytes">A name's or a path's bytes, without a NUL at the end.</param>
    /// <returns>The text.</returns>
    public static string TextOf(ReadOnlySpan<byte> bytes)
    {
        StringBuilder text = new(bytes.Length);
        while (!bytes.IsEmpty)
        {
            bool isValid = Rune.DecodeFromUtf8(bytes, out Rune rune, out int length) == System.Buffers.OperationStatus.Done;
            if (isValid)
            {
                text.Append(rune.ToString());
            }
            else
            {
                AppendEscaped(text, bytes[..length]);
            }

            bytes = bytes[length..];
        }

        return text.ToString();
    }

    /// <summary>Gives the bytes a text stands for; half a surrogate pair that stands for no byte becomes U+FFFD.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes, without a NUL at the end.</returns>
    public static byte[] Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!HasByteOutsideUtf8(text))
        {
            return Encoding.UTF8.GetBytes(text);
        }

        List<byte> bytes = new(text.Length + 8);
        int start = 0;
        for (int index = IndexOfEscape(text, 0); index >= 0; index = IndexOfEscape(text, start))
        {
            bytes.AddRange(Encoding.UTF8.GetBytes(text[start..index]));
            bytes.Add((byte)(text[index] - EscapeBase));
            start = index + 1;
        }

        bytes.AddRange(Encoding.UTF8.GetBytes(text[start..]));
        return [.. bytes];
    }

    /// <summary>Gives the bytes a path stands for as the C library takes a path, with a NUL at the end.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The bytes.</returns>
    public static byte[] NullTerminated(string path) => [.. Of(path), 0];

    /// <summary>Tells whether a text stands for bytes that are not all UTF-8, which .NET's own file functions would turn into U+FFFD, the name of another file.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool HasByteOutsideUtf8(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return IndexOfEscape(text, 0) >= 0;
    }

    /// <summary>
    /// Gives a text as it is shown, with U+FFFD for what is not UTF-8: one for each character cut short, as .NET and Rust read bytes,
    /// and so not one for each byte.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>Text without a byte's stand-in; <paramref name="text"/> itself when it has none.</returns>
    public static string ReplacementTextOf(string text) => HasByteOutsideUtf8(text) ? Encoding.UTF8.GetString(Of(text)) : text;

    /// <summary>Orders two texts by the bytes they stand for, as Go orders strings.</summary>
    /// <param name="first">The first text.</param>
    /// <param name="second">The second text.</param>
    /// <returns>Less than zero when <paramref name="first"/> comes first, zero when they are equal, greater than zero otherwise.</returns>
    public static int Compare(string first, string second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        // UTF-16 code units sort as UTF-8 bytes do, but for surrogates.
        return first.AsSpan().ContainsAnyInRange('\uD800', '\uDFFF') || second.AsSpan().ContainsAnyInRange('\uD800', '\uDFFF')
            ? Of(first).AsSpan().SequenceCompareTo(Of(second))
            : string.CompareOrdinal(first, second);
    }

    private static void AppendEscaped(StringBuilder text, ReadOnlySpan<byte> invalid)
    {
        foreach (byte value in invalid)
        {
            text.Append((char)(EscapeBase + value));
        }
    }

    private static int IndexOfEscape(string text, int start)
    {
        int index = start;
        while (index < text.Length)
        {
            if (char.IsSurrogatePair(text, index))
            {
                index += 2;
                continue;
            }

            if (text[index] is >= '\uDC80' and <= '\uDCFF')
            {
                return index;
            }

            index++;
        }

        return -1;
    }
}
