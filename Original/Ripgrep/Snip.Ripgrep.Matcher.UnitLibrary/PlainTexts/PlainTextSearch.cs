using System.Buffers;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher.PlainTexts;

/// <summary>
/// Searches for a list of plain texts without a .NET expression, which takes much time and memory for a long list (ADR-0456). As in ripgrep, the
/// match at a place is the text that comes first in the list, not the longest.
/// </summary>
internal sealed class PlainTextSearch : ITextSearch
{
    /// <summary>The fewest texts it is used for. For fewer, an expression of .NET's was measured to be as fast or faster.</summary>
    internal const int FewestTexts = 1000;

    /// <summary>More characters than this in all texts together do not fit in the arrays of <see cref="BackwardTrie"/>.</summary>
    internal const long MostCharacters = 2_000_000_000;

    /// <summary>From how many texts on what reading them left behind, about 100 bytes for each, is given back before more memory is taken.</summary>
    internal const int ManyTexts = 100_000;

    private const int CharactersBetweenLooks = 65536;

    /// <summary>What ends a line under one option or another, and what stands for bytes that are not UTF-8. The expressions know how to treat them.</summary>
    private static readonly SearchValues<char> Special = SearchValues.Create(['\0', '\n', '\r', SearchedText.InvalidBytes]);

    private readonly IReadOnlyList<string> texts;
    private readonly bool ignoresCase;
    private readonly CancellationToken cancellation;
    private readonly BackwardTrie trie;

    /// <summary>Prepares the search.</summary>
    /// <param name="texts">The texts, which <see cref="CanSearchFor"/> takes.</param>
    /// <param name="ignoresCase">Whether letters match in either case.</param>
    /// <param name="cancellation">Stops this, and every search.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellation"/> was cancelled.</exception>
    public PlainTextSearch(IReadOnlyList<string> texts, bool ignoresCase, CancellationToken cancellation)
    {
        // Folding keeps every length.
        this.texts = texts;
        this.ignoresCase = ignoresCase;
        this.cancellation = cancellation;
        if (texts.Count >= ManyTexts)
        {
            GC.Collect();
        }

        trie = new BackwardTrie(ignoresCase ? [.. texts.Select(CaseFolding.Fold)] : texts, cancellation);
    }

    /// <summary>Whether the patterns are plain texts, long enough a list of them, and matched wherever they are.</summary>
    /// <param name="options">The search options.</param>
    /// <param name="mostCharacters">The most characters all texts may have together.</param>
    public static bool CanSearchFor(MatcherOptions options, long mostCharacters = MostCharacters) =>
        TakesSuchOptions(options)
        && options.Patterns.All(text => IsPlain(text, options.FixedStrings))
        && options.Patterns.Sum(text => (long)text.Length) <= mostCharacters;

    /// <inheritdoc/>
    public bool IsMatch(string text)
    {
        return FindStarts(Prepare(text), 0, null);
    }

    /// <inheritdoc/>
    public IEnumerable<CapturedMatch> FindEach(string text, int start)
    {
        List<MatchSpan> starts = [];
        FindStarts(Prepare(text), start, starts);
        int next = start;
        int endOfText = -1;
        for (int index = starts.Count - 1; index >= 0; index--)
        {
            MatchSpan span = starts[index];

            // An empty match straight after another match is left out, and one within a pair of surrogates.
            if (span.Index >= next && !(span.Length == 0 && (span.Index == endOfText || IsWithinPair(text, span.Index))))
            {
                next = span.Index + span.Length;
                endOfText = next;
                yield return new PlainTextMatch(span);
            }
        }
    }

    /// <inheritdoc/>
    public CapturedMatch? FindInRest(string text, int start) => FindEach(text, start).FirstOrDefault();

    private static bool TakesSuchOptions(MatcherOptions options) => options.Patterns.Count >= FewestTexts && !MatchesOtherwise(options);

    /// <summary>Whether an option asks for more than to find the texts wherever they are.</summary>
    private static bool MatchesOtherwise(MatcherOptions options) => options.Pcre2 || options.NoUnicode || options.WordRegexp || options.LineRegexp;

    private static bool IsPlain(string text, bool isFixed) =>
        (isFixed || PatternLimits.HasNoMetaCharacter(text)) && !text.AsSpan().ContainsAny(Special) && HasWholeCharacters(text);

    /// <summary>Whether a text has no half of a character past U+FFFF alone. None read from bytes has.</summary>
    private static bool HasWholeCharacters(string text)
    {
        for (int index = 0; index < text.Length; index++)
        {
            if (char.IsSurrogatePair(text, index))
            {
                index++;
            }
            else if (char.IsSurrogate(text[index]))
            {
                return false;
            }
        }

        return true;
    }

    private string Prepare(string text) => ignoresCase ? CaseFolding.Fold(text) : text;

    /// <summary>Finds each place from <paramref name="start"/> on where a text starts, the last place first, and which text comes first in the list there.</summary>
    /// <param name="text">The text to look in.</param>
    /// <param name="start">The first place.</param>
    /// <param name="found">Takes them; null when it is enough to know that there is one.</param>
    /// <returns>Whether there is one, when nothing takes them.</returns>
    private bool FindStarts(string text, int start, List<MatchSpan>? found)
    {
        cancellation.ThrowIfCancellationRequested();
        int node = BackwardTrie.Root;
        for (int index = text.Length; index >= start; index--)
        {
            node = index == text.Length ? node : trie.Read(node, text[index]);
            int first = trie.FirstTextAt(node);
            if (first != BackwardTrie.None)
            {
                if (found is null)
                {
                    return true;
                }

                found.Add(new MatchSpan(index, texts[first].Length));
            }

            if (index % CharactersBetweenLooks == 0)
            {
                cancellation.ThrowIfCancellationRequested();
            }
        }

        return false;
    }

    private static bool IsWithinPair(string text, int index) => index > 0 && index < text.Length && char.IsSurrogatePair(text[index - 1], text[index]);
}
