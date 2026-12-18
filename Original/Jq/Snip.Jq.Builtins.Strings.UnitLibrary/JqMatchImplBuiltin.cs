using Snip.Jq.Builtins.Strings.Oniguruma;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings;

/// <summary>
/// jq's <c>_match_impl(re; modifiers; test)</c> (<c>f_match</c>), behind builtin.jq's <c>match</c>, <c>test</c>,
/// <c>capture</c>, <c>scan</c>, <c>splits</c>, <c>split/2</c>, <c>sub</c> and <c>gsub</c>: with test true, whether
/// the regex matches the input string; otherwise the array of match objects. jq compiles the regex with Oniguruma;
/// snip translates it to .NET (ADR-0144).
/// </summary>
internal sealed class JqMatchImplBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "_match_impl";

    /// <inheritdoc/>
    public int Arity => 3;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        string text = input is JqString searched ? searched.Value : throw JqTypeErrorText.For(input, "cannot be matched, as it is not a string");
        string pattern = arguments[0] is JqString regex ? regex.Value : throw JqTypeErrorText.For(arguments[0], "is not a string");
        JqRegexModifiers modifiers = JqRegexModifiers.Parse(arguments[1]);
        JqCompiledRegex compiled = JqCompiledRegex.For(pattern, modifiers);
        IEnumerable<JqRegexHit> hits = new JqRegexSearch(compiled, text, modifiers).Hits();
        if (arguments[2] is JqBoolean { Value: true })
        {
            return hits.Any() ? JqValue.True : JqValue.False;
        }

        JqCodePointCounter counter = new(text);
        return new JqArray([.. hits.Select(hit => (JqValue)JqMatchObjects.Create(text, hit, compiled.GroupNames, counter))]);
    }
}
