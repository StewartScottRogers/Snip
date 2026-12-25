using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings.Formats;

/// <summary>
/// jq's <c>@sh</c>: the input, or each element of an input array, as a POSIX shell word, strings in single quotes and
/// other scalars as JSON, separated by spaces.
/// </summary>
internal static class JqShellFormat
{
    private static readonly Dictionary<char, string> Escapes = new() { ['\''] = "'\\''" };

    /// <summary>Formats a value as shell words.</summary>
    /// <param name="input">The value.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The words.</returns>
    public static JqValue Format(JqValue input, CancellationToken cancellation)
    {
        IReadOnlyList<JqValue> words = input is JqArray array ? array.Elements : [input];
        return new JqString(string.Join(' ', words.Select(word => Word(word, cancellation))));
    }

    private static string Word(JqValue word, CancellationToken cancellation) => word switch
    {
        JqString text => "'" + JqStringEscaping.Escape(text.Value, Escapes, cancellation) + "'",
        JqArray or JqObject => throw JqTypeErrorText.For(word, "can not be escaped for shell"),
        _ => JqTypeErrorText.ToJson(word),
    };
}
