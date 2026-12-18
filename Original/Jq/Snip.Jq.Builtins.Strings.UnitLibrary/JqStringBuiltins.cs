using Snip.Jq.Evaluator.Catalogue;

namespace Snip.Jq.Builtins.Strings;

/// <summary>
/// Registers jq-1.8.2's string, format and regex C builtins in a catalogue: <c>startswith</c>, <c>endswith</c>,
/// <c>split/1</c>, <c>trim</c>, <c>ltrim</c>, <c>rtrim</c>, <c>format</c> and <c>_match_impl</c>. builtin.jq's
/// definitions on top of them (<c>join</c>, <c>ltrimstr</c>, <c>rtrimstr</c>, <c>trimstr</c>, <c>match</c>,
/// <c>test</c>, <c>capture</c>, <c>scan</c>, <c>splits</c>, <c>split/2</c>, <c>sub</c>, <c>gsub</c>,
/// <c>ascii_downcase</c>, <c>ascii_upcase</c>) are in Snip.Jq.Evaluator's prelude, bound once these are registered.
/// </summary>
public static class JqStringBuiltins
{
    /// <summary>
    /// Adds the string builtins to a catalogue.
    /// </summary>
    /// <param name="catalogue">The catalogue to fill.</param>
    public static void Register(JqBuiltinCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        IJqBuiltin[] builtins =
        [
            new JqStartsWithBuiltin(), new JqEndsWithBuiltin(), new JqSplitBuiltin(), new JqTrimBuiltin("trim", true, true),
            new JqTrimBuiltin("ltrim", true, false), new JqTrimBuiltin("rtrim", false, true), new JqFormatBuiltin(),
            new JqMatchImplBuiltin(),
        ];
        foreach (IJqBuiltin builtin in builtins)
        {
            catalogue.Register(builtin);
        }
    }
}
