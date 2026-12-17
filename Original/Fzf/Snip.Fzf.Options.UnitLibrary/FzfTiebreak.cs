namespace Snip.Fzf.Options;

/// <summary>One of fzf's <c>--tiebreak</c> sort criteria.</summary>
public enum FzfTiebreak
{
    /// <summary>Prefers the shorter line (<c>length</c>).</summary>
    Length,

    /// <summary>Prefers the line with the shorter matched chunk (<c>chunk</c>).</summary>
    Chunk,

    /// <summary>Prefers the line whose match is nearer the file name (<c>pathname</c>).</summary>
    Pathname,

    /// <summary>Prefers the line whose match begins earlier (<c>begin</c>).</summary>
    Begin,

    /// <summary>Prefers the line whose match ends nearer the end (<c>end</c>).</summary>
    End,

    /// <summary>Prefers the line that came first in the input (<c>index</c>).</summary>
    Index,
}
