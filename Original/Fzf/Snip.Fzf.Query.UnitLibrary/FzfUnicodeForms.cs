using System.Text;

namespace Snip.Fzf.Query;

/// <summary>fzf's <c>toNFC</c> and <c>nfdAlt</c>: the Unicode normal forms a normalised query is matched in.</summary>
internal static class FzfUnicodeForms
{
    /// <summary>Composes a query that is already composed or fully decomposed; a mixed query is kept as it is.</summary>
    /// <param name="text">The query.</param>
    /// <returns>The query to parse, and whether its terms get a decomposed alternative.</returns>
    public static (string Text, bool HasAlternative) ToComposed(string text)
    {
        string composed = text.Normalize(NormalizationForm.FormC);
        return composed == text || text.Normalize(NormalizationForm.FormD) == text ? (composed, true) : (text, false);
    }

    /// <summary>The text's canonical decomposition, when it differs from the text.</summary>
    /// <param name="text">A term's text.</param>
    /// <returns>The decomposed text, or <see langword="null"/> when decomposing changes nothing.</returns>
    public static string? DecomposedAlternative(string text)
    {
        string decomposed = text.Normalize(NormalizationForm.FormD);
        return decomposed == text ? null : decomposed;
    }
}
