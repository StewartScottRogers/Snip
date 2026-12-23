namespace Snip.Ripgrep.Searcher.Search;

/// <summary>A part of a <see cref="WholeText"/>, counted in UTF-16 code units.</summary>
/// <param name="Start">Where it starts.</param>
/// <param name="End">Where it ends.</param>
internal readonly record struct TextSpan(int Start, int End)
{
    /// <summary>Whether it holds nothing.</summary>
    public bool IsEmpty => Start == End;
}
