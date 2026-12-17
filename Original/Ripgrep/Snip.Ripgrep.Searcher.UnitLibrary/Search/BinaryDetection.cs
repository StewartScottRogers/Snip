namespace Snip.Ripgrep.Searcher.Search;

/// <summary>What the searcher does when it reads a NUL byte, ripgrep's binary file heuristic.</summary>
public enum BinaryDetection
{
    /// <summary>No detection: NUL bytes are searched as text (<c>-a/--text</c>, or <c>--null-data</c>).</summary>
    None,

    /// <summary>Report the NUL's offset and stop at once, unsearched: how ripgrep treats a file its walk found.</summary>
    Quit,

    /// <summary>Report the NUL's offset, read every NUL as a line terminator and keep searching: <c>--binary</c>, and files named on the command line.</summary>
    Convert,
}
