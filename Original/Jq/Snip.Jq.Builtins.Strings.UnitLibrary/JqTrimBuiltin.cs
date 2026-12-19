using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings;

/// <summary>
/// jq's <c>trim</c>, <c>ltrim</c> and <c>rtrim</c> (builtin.c's <c>string_trim</c>): the input string without the
/// whitespace jq's <c>jvp_codepoint_is_whitespace</c> names at its start, its end or both.
/// </summary>
/// <param name="name">The builtin's name.</param>
/// <param name="trimStart">Whether whitespace at the start goes.</param>
/// <param name="trimEnd">Whether whitespace at the end goes.</param>
internal sealed class JqTrimBuiltin(string name, bool trimStart, bool trimEnd) : IJqBuiltin
{
    private static readonly char[] Whitespace =
    [
        '\u0009', '\u000A', '\u000B', '\u000C', '\u000D', '\u0020', '\u0085', '\u00A0', '\u1680', '\u2000', '\u2001',
        '\u2002', '\u2003', '\u2004', '\u2005', '\u2006', '\u2007', '\u2008', '\u2009', '\u200A', '\u2028', '\u2029',
        '\u202F', '\u205F', '\u3000',
    ];

    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        string text = input is JqString value ? value.Value : throw new JqError("trim input must be a string");
        text = trimStart ? text.TrimStart(Whitespace) : text;
        return new JqString(trimEnd ? text.TrimEnd(Whitespace) : text);
    }
}
