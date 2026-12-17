using Snip.Fzf.Algorithm;
using Snip.Fzf.Options;

namespace Snip.Fzf.Query;

/// <summary>Parses a query into fzf's term sets, as fzf 0.76.0's <c>BuildPattern</c> and <c>parseTerms</c>.</summary>
internal static class FzfQueryTermParser
{
    /// <summary>Removes leading spaces and trailing spaces that are not escaped, as fzf does to an extended query.</summary>
    /// <param name="query">The query as typed.</param>
    /// <returns>The trimmed query.</returns>
    public static string TrimExtended(string query)
    {
        string trimmed = query.TrimStart(' ');
        while (trimmed.EndsWith(' ') && !trimmed.EndsWith("\\ ", StringComparison.Ordinal))
        {
            trimmed = trimmed[..^1];
        }

        return trimmed;
    }

    /// <summary>Parses an extended query: space-separated term sets that all must match, each set a <c>|</c>-joined list of which one must.</summary>
    /// <param name="query">The trimmed query.</param>
    /// <param name="fuzzy">Whether a plain term is fuzzy.</param>
    /// <param name="caseMode">The case mode.</param>
    /// <param name="normalize">Whether Latin letters are folded.</param>
    /// <returns>The term sets, in the query's order.</returns>
    public static IReadOnlyList<IReadOnlyList<FzfQueryTerm>> ParseExtended(string query, bool fuzzy, FzfCaseMode caseMode, bool normalize)
    {
        (string text, bool hasAlternative) = Compose(query, normalize);
        List<IReadOnlyList<FzfQueryTerm>> sets = [];
        List<FzfQueryTerm> set = [];
        bool switchSet = false;
        bool afterBar = false;
        foreach (string token in text.Replace("\\ ", "\t", StringComparison.Ordinal).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            FoldedText folded = FoldCase(token.Replace('\t', ' '), caseMode, normalize);
            if (IsBar(folded.Text, set, afterBar))
            {
                (switchSet, afterBar) = (false, true);
                continue;
            }

            afterBar = false;
            FzfQueryTerm? term = ParseOperators(folded, fuzzy, hasAlternative);
            if (term is null)
            {
                continue;
            }

            if (switchSet)
            {
                sets.Add(set);
                set = [];
            }

            set.Add(term);
            switchSet = true;
        }

        if (set.Count > 0)
        {
            sets.Add(set);
        }

        return sets;
    }

    /// <summary>Parses a query under <c>--no-extended</c>: the whole query is one term, fuzzy unless <paramref name="fuzzy"/> is <see langword="false"/>.</summary>
    /// <param name="query">The query as typed.</param>
    /// <param name="fuzzy">Whether the term is fuzzy.</param>
    /// <param name="caseMode">The case mode.</param>
    /// <param name="normalize">Whether Latin letters are folded.</param>
    /// <returns>One term set of one term, or no term set for an empty query.</returns>
    public static IReadOnlyList<IReadOnlyList<FzfQueryTerm>> ParseBasic(string query, bool fuzzy, FzfCaseMode caseMode, bool normalize)
    {
        if (query.Length == 0)
        {
            return [];
        }

        (string text, bool hasAlternative) = Compose(query, normalize);
        FoldedText folded = FoldCase(text, caseMode, normalize);
        FzfQueryTermKind kind = fuzzy ? FzfQueryTermKind.Fuzzy : FzfQueryTermKind.Exact;
        return [[NewTerm(kind, false, folded.Text, folded, hasAlternative)]];
    }

    private static bool IsBar(string text, List<FzfQueryTerm> set, bool afterBar) => set.Count > 0 && !afterBar && text == "|";

    private static FoldedText FoldCase(string text, FzfCaseMode caseMode, bool normalize)
    {
        string lower = text.ToLowerInvariant();
        bool caseSensitive = caseMode == FzfCaseMode.Respect || (caseMode == FzfCaseMode.Smart && text != lower);
        bool normalizeTerm = normalize && LatinNormalization.Normalize(lower) == lower;
        return new FoldedText(caseSensitive ? text : lower, caseSensitive, normalizeTerm);
    }

    private static FzfQueryTerm? ParseOperators(FoldedText folded, bool fuzzy, bool hasAlternative)
    {
        string text = folded.Text;
        FzfQueryTermKind kind = fuzzy ? FzfQueryTermKind.Fuzzy : FzfQueryTermKind.Exact;
        bool inverse = text.StartsWith('!');
        if (inverse)
        {
            (kind, text) = (FzfQueryTermKind.Exact, text[1..]);
        }

        if (text != "$" && text.EndsWith('$'))
        {
            (kind, text) = (FzfQueryTermKind.Suffix, text[..^1]);
        }

        (kind, text) = ParseLeadingOperator(kind, inverse, text, fuzzy);
        return text.Length > 0 ? NewTerm(kind, inverse, text, folded, hasAlternative) : null;
    }

    private static (FzfQueryTermKind Kind, string Text) ParseLeadingOperator(FzfQueryTermKind kind, bool inverse, string text, bool fuzzy)
    {
        if (IsQuoted(text))
        {
            return (FzfQueryTermKind.ExactBoundary, text[1..^1]);
        }

        return FirstCharacter(text) switch
        {
            '\'' => (QuotedKind(fuzzy, inverse), text[1..]),
            '^' => (kind == FzfQueryTermKind.Suffix ? FzfQueryTermKind.Equal : FzfQueryTermKind.Prefix, text[1..]),
            _ => (kind, text),
        };
    }

    private static bool IsQuoted(string text) => text.Length > 2 && text[0] == '\'' && text[^1] == '\'';

    private static char FirstCharacter(string text) => text.Length > 0 ? text[0] : '\0';

    private static FzfQueryTermKind QuotedKind(bool fuzzy, bool inverse) => fuzzy && !inverse ? FzfQueryTermKind.Exact : FzfQueryTermKind.Fuzzy;

    private static (string Text, bool HasAlternative) Compose(string query, bool normalize) =>
        normalize ? FzfUnicodeForms.ToComposed(query) : (query, false);

    private static FzfQueryTerm NewTerm(FzfQueryTermKind kind, bool inverse, string text, FoldedText folded, bool hasAlternative) =>
        new(kind, inverse, text, hasAlternative ? FzfUnicodeForms.DecomposedAlternative(text) : null, folded.CaseSensitive, folded.Normalize);

    private readonly record struct FoldedText(string Text, bool CaseSensitive, bool Normalize);
}
