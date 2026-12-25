using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Writing;

/// <summary>
/// Gives the text jq-1.8.2 writes for one result of the program, translated from the output step of
/// <c>process</c> in <c>src/main.c</c>. With <c>-r</c>, a string is written as its text, unless
/// <c>-a</c> is given too, when it is written quoted and escaped, with no colour and no record
/// separator. Any other result is dumped, after a record separator with <c>--seq</c>. A line feed
/// follows unless <c>-j</c> or <c>--raw-output0</c>, and a NUL follows with <c>--raw-output0</c>.
/// </summary>
public static class JqResultWriter
{
    /// <summary>The message jq writes, after <c>jq: error (at &lt;location&gt;): </c>, for a string containing NUL under <c>--raw-output0</c>; it then exits 5.</summary>
    public const string NulWithRawOutput0Message = "Cannot dump a string containing NUL with --raw-output0 option";

    private const char RecordSeparator = '\u001e';

    /// <summary>Gives the text jq writes for <paramref name="result"/>, line feeds as LF.</summary>
    /// <param name="result">The result.</param>
    /// <param name="options">How to write it.</param>
    /// <param name="text">The text to write, or empty when the result cannot be written.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns><see langword="false"/> when the result is a string containing NUL under <c>--raw-output0</c>, which jq writes nothing for and reports as <see cref="NulWithRawOutput0Message"/>.</returns>
    public static bool TryFormat(JqValue result, JqOutputOptions options, out string text, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(options);
        string? body = result is JqString raw && options.RawOutput ? RawText(raw, options) : DumpedText(result, options, cancellation);
        text = body is null ? string.Empty : body + Terminator(options);
        return body is not null;
    }

    private static string DumpedText(JqValue result, JqOutputOptions options, CancellationToken cancellation)
    {
        return (options.Seq ? RecordSeparator.ToString() : string.Empty) + JqValueDumper.Dump(result, options.Dump, cancellation);
    }

    private static string Terminator(JqOutputOptions options)
    {
        return (options.NoLineFeed ? string.Empty : "\n") + (options.NulAfterEachResult ? "\0" : string.Empty);
    }

    private static string? RawText(JqString raw, JqOutputOptions options)
    {
        if (options.Dump.Ascii)
        {
            StringBuilder quoted = new();
            JqStringText.AppendQuoted(raw.Value, ascii: true, quoted);
            return quoted.ToString();
        }

        return options.NulAfterEachResult && raw.Value.Contains('\0', StringComparison.Ordinal) ? null : raw.Value;
    }
}
