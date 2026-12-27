using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Dcf;

/// <summary>
/// Splits DCF input at each line feed, whatever <c>--irs</c> says, as mlr 6.24.0 does. A carriage return stays on its line,
/// where it is trimmed off a name or value and shows in the message about a line without a colon.
/// </summary>
internal static class DcfInputLines
{
    /// <summary>Splits the input lazily.</summary>
    /// <param name="input">The input.</param>
    /// <returns>The lines, without their line feeds; nothing after the last line feed is no line.</returns>
    /// <exception cref="MillerFormatException">A line is longer than a .NET string can be.</exception>
    public static IEnumerable<string> Of(TextReader input)
    {
        RecordTextWindow window = new(input, "\n", RecordTextLimit.LongestText);
        while (window.ReadToSeparator() is { } line)
        {
            yield return line;
        }

        string rest = window.Rest();
        if (rest.Length > 0)
        {
            yield return rest;
        }
    }
}
