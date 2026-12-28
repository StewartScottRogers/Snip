using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dkvpx;

/// <summary>
/// What the DKVPX reader takes from the main options. mlr takes one character for each separator, reads no separator
/// regular expression and no <c>--repifs</c>, and takes a comment prefix of one byte only.
/// </summary>
/// <param name="Field">The field separator.</param>
/// <param name="Pair">The pair separator.</param>
/// <param name="CommentPrefix">The prefix of a line to leave out where a record would start, or <see langword="null"/> for none.</param>
/// <param name="InferType">How a value's text becomes a typed value.</param>
internal sealed record DkvpxReaderSeparators(string Field, string Pair, string? CommentPrefix, Func<string, MillerValue> InferType)
{
    /// <summary>Checks the options as mlr does, in its order.</summary>
    /// <param name="options">The options.</param>
    /// <returns>What the reader takes from them.</returns>
    /// <exception cref="MillerFormatException">A separator is not one the reader takes.</exception>
    public static DkvpxReaderSeparators Resolve(RecordReaderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        CheckRecordSeparator(options.RecordSeparator);
        string field = OneCharacter(options.FieldSeparator ?? DkvpxFormat.Separators.FieldSeparator, "IFS");
        string pair = OneCharacter(options.PairSeparator ?? DkvpxFormat.Separators.PairSeparator, "IPS");
        return new DkvpxReaderSeparators(field, pair, OneByteCommentPrefix(options), options.InferType);
    }

    private static void CheckRecordSeparator(string? separator)
    {
        if (separator is not (null or "\n" or "\r\n"))
        {
            throw new MillerFormatException("mlr: for DKVPX, IRS cannot be altered; LF vs CR/LF is autodetected");
        }
    }

    private static string? OneByteCommentPrefix(RecordReaderOptions options) =>
        options.Comments != CommentHandling.None && MillerTextEncoding.Instance.GetByteCount(options.CommentPrefix) == 1 ? options.CommentPrefix : null;

    private static string OneCharacter(string separator, string name)
    {
        int count = 0;
        foreach (Rune _ in separator.EnumerateRunes())
        {
            count++;
        }

        return count == 1 ? separator : throw new MillerFormatException($"mlr: for DKVPX, {name} can only be a single character");
    }
}
