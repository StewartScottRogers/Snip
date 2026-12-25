using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings.Formats;

/// <summary>
/// jq's <c>@html</c>: the input's text with <c>&amp;</c>, <c>&lt;</c>, <c>&gt;</c>, <c>'</c> and <c>"</c> as HTML
/// entities.
/// </summary>
internal static class JqHtmlFormat
{
    private static readonly Dictionary<char, string> Escapes = new()
    {
        ['&'] = "&amp;",
        ['<'] = "&lt;",
        ['>'] = "&gt;",
        ['\''] = "&apos;",
        ['"'] = "&quot;",
    };

    /// <summary>Formats a value as HTML text.</summary>
    /// <param name="input">The value.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The escaped text.</returns>
    public static JqValue Format(JqValue input, CancellationToken cancellation) => new JqString(JqStringEscaping.Escape(JqTypeErrorText.ToText(input, cancellation), Escapes, cancellation));
}
