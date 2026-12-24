using System.Text;

namespace Snip.Miller;

/// <summary>
/// Checks input whose file <c>-I</c> will replace: nothing in it may be lost without an error. Bytes that are not UTF-8, which snip
/// would turn into U+FFFD (BL-640), and input that fails as it is read, which most readers take for its end, both stop the run.
/// </summary>
internal static class MillerLosslessInput
{
    /// <summary>Gives a stream's bytes a segment at a time.</summary>
    /// <param name="input">The stream, which stays open.</param>
    /// <returns>The segments, each valid until the next is asked for.</returns>
    public static IEnumerable<ReadOnlyMemory<byte>> SegmentsOf(Stream input)
    {
        byte[] buffer = new byte[MillerInputDecompression.LargestSegment];
        for (int count = input.Read(buffer); count > 0; count = input.Read(buffer))
        {
            yield return buffer.AsMemory(0, count);
        }
    }

    /// <summary>Gives the segments on, and stops the run at the first thing that would be lost.</summary>
    /// <param name="segments">The input's bytes, at most <see cref="MillerInputDecompression.LargestSegment"/> in each segment.</param>
    /// <param name="fileName">The input's name, for the message.</param>
    /// <returns>The same segments. Reading them throws a <see cref="MillerStopException"/>, which no reader takes for the end of the input.</returns>
    public static IEnumerable<ReadOnlyMemory<byte>> Check(IEnumerable<ReadOnlyMemory<byte>> segments, string fileName)
    {
        Decoder decoder = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetDecoder();
        char[] text = new char[MillerInputDecompression.LargestSegment + 2];
        using IEnumerator<ReadOnlyMemory<byte>> remaining = segments.GetEnumerator();
        while (MoveNextOrStop(remaining))
        {
            Decode(decoder, remaining.Current.Span, text, isEnd: false, fileName);
            yield return remaining.Current;
        }

        Decode(decoder, [], text, isEnd: true, fileName);
    }

    private static bool MoveNextOrStop(IEnumerator<ReadOnlyMemory<byte>> segments)
    {
        try
        {
            return segments.MoveNext();
        }
        catch (IOException exception)
        {
            throw new MillerStopException($"mlr: {exception.Message}\n", exception);
        }
    }

    private static void Decode(Decoder decoder, ReadOnlySpan<byte> bytes, char[] text, bool isEnd, string fileName)
    {
        try
        {
            decoder.GetChars(bytes, text, isEnd);
        }
        catch (DecoderFallbackException exception)
        {
            throw new MillerStopException($"mlr: {fileName} holds bytes that are not UTF-8, which -I cannot keep yet\n", exception);
        }
    }
}
