using System.Buffers;
using System.Text;

namespace Snip.Miller;

/// <summary>
/// Go's <c>filepath.Match</c> on Windows, for one file name: <c>*</c>, <c>?</c> and <c>[a-z]</c> or <c>[^a-z]</c>, with no escape character.
/// Translated from go1.26.10's <c>src/path/filepath/match.go</c> (BSD-3-Clause, Copyright 2010 The Go Authors).
/// </summary>
/// <remarks>
/// It works on UTF-8 as Go does: a star may end inside a character, and each byte left of that character is then one for <c>?</c> and a class.
/// Letter case counts, also on Windows, and a star matches a dot at the start of a name.
/// </remarks>
internal static class GoFileNamePattern
{
    private const byte Star = (byte)'*';

    // What the private methods answer instead of a length or a character.
    private const int NoMatch = -1;
    private const int Malformed = -2;

    /// <summary>Tells whether a name matches a pattern.</summary>
    /// <param name="pattern">The pattern, as UTF-8.</param>
    /// <param name="name">The name, as UTF-8, with no separator in it.</param>
    /// <returns>
    /// Whether it does, or <see langword="null"/> when a class of the pattern is malformed. As in Go, what follows the part that failed to match
    /// is not checked.
    /// </returns>
    public static bool? Matches(ReadOnlySpan<byte> pattern, ReadOnlySpan<byte> name)
    {
        while (!pattern.IsEmpty)
        {
            ReadOnlySpan<byte> afterStars = pattern.TrimStart(Star);
            bool startsWithStar = afterStars.Length < pattern.Length;
            if (afterStars.IsEmpty)
            {
                return true;
            }

            int chunkLength = ChunkLength(afterStars);
            pattern = afterStars[chunkLength..];
            int rest = FindChunk(afterStars[..chunkLength], name, startsWithStar, isLast: pattern.IsEmpty);
            if (rest < 0)
            {
                return rest == Malformed ? null : false;
            }

            name = name[^rest..];
        }

        return name.IsEmpty;
    }

    /// <summary>Finds where the next star outside a class is.</summary>
    private static int ChunkLength(ReadOnlySpan<byte> pattern)
    {
        bool inClass = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            if (pattern[i] == Star && !inClass)
            {
                return i;
            }

            inClass = pattern[i] == (byte)'[' || (inClass && pattern[i] != (byte)']');
        }

        return pattern.Length;
    }

    /// <summary>Matches a chunk where the name starts or, after a star, at the first later byte where it matches.</summary>
    /// <returns>How many bytes of the name are left, <see cref="NoMatch"/> or <see cref="Malformed"/>.</returns>
    private static int FindChunk(ReadOnlySpan<byte> chunk, ReadOnlySpan<byte> name, bool afterStar, bool isLast)
    {
        int lastStart = afterStar ? name.Length : 0;
        for (int start = 0; start <= lastStart; start++)
        {
            int rest = MatchChunk(chunk, name[start..]);
            if (rest != NoMatch && (!isLast || rest <= 0))
            {
                return rest;
            }
        }

        return NoMatch;
    }

    /// <summary>Matches a chunk without stars with the start of a text. After a mismatch it reads on, only to check the classes.</summary>
    /// <returns>As <see cref="FindChunk"/>.</returns>
    private static int MatchChunk(ReadOnlySpan<byte> chunk, ReadOnlySpan<byte> text)
    {
        bool failed = false;
        while (!chunk.IsEmpty)
        {
            int length = MatchOne(ref chunk, failed ? [] : text);
            if (length == Malformed)
            {
                return Malformed;
            }

            failed |= length == NoMatch;
            text = text[Math.Max(0, length)..];
        }

        return failed ? NoMatch : text.Length;
    }

    /// <summary>Reads one character, <c>?</c> or class of a chunk and matches it with the start of a text.</summary>
    /// <returns>How many bytes of the text it takes, <see cref="NoMatch"/>, as always for an empty text, or <see cref="Malformed"/>.</returns>
    private static int MatchOne(ref ReadOnlySpan<byte> chunk, ReadOnlySpan<byte> text)
    {
        byte first = chunk[0];
        chunk = chunk[1..];
        if (first == (byte)'[')
        {
            return MatchClass(ref chunk, text);
        }

        if (text.IsEmpty)
        {
            return NoMatch;
        }

        if (first == (byte)'?')
        {
            _ = FirstCharacter(text, out int length);
            return length;
        }

        return first == text[0] ? 1 : NoMatch;
    }

    /// <summary>Reads a class after its <c>[</c> and matches it.</summary>
    /// <returns>As <see cref="MatchOne"/>.</returns>
    private static int MatchClass(ref ReadOnlySpan<byte> chunk, ReadOnlySpan<byte> text)
    {
        bool isNegated = chunk.StartsWith("^"u8);
        chunk = isNegated ? chunk[1..] : chunk;
        int character = FirstCharacter(text, out int length);
        bool isListed = false;
        do
        {
            if (!TryReadRange(ref chunk, character, out bool isInRange))
            {
                return Malformed;
            }

            isListed |= isInRange;
        }
        while (chunk[0] != (byte)']');

        chunk = chunk[1..];
        return isListed == isNegated || text.IsEmpty ? NoMatch : length;
    }

    /// <summary>Reads <c>a</c> or <c>a-z</c> in a class, and tells whether it holds a character; it fails when it is malformed.</summary>
    private static bool TryReadRange(ref ReadOnlySpan<byte> chunk, int character, out bool isInRange)
    {
        int low = ReadClassCharacter(ref chunk);
        int high = low;
        if (low != Malformed && chunk[0] == (byte)'-')
        {
            chunk = chunk[1..];
            high = ReadClassCharacter(ref chunk);
        }

        isInRange = low <= character && character <= high;
        return high != Malformed;
    }

    /// <summary>Reads one character of a class; <see cref="Malformed"/> when none may stand there or nothing follows it.</summary>
    private static int ReadClassCharacter(ref ReadOnlySpan<byte> chunk)
    {
        if (chunk.IsEmpty || chunk[0] is (byte)'-' or (byte)']')
        {
            return Malformed;
        }

        int character = FirstCharacter(chunk, out int length);
        chunk = chunk[length..];
        return chunk.IsEmpty ? Malformed : character;
    }

    /// <summary>Decodes the first character as Go does: a byte that starts none is U+FFFD and one byte long.</summary>
    private static int FirstCharacter(ReadOnlySpan<byte> text, out int length)
    {
        if (Rune.DecodeFromUtf8(text, out Rune character, out length) != OperationStatus.Done)
        {
            length = 1;
        }

        return character.Value;
    }
}
