namespace Snip.Ripgrep.Printer.Colours;

/// <summary>The kinds of output a <c>--colors</c> spec colours, the first field of <c>type:spec:value</c>.</summary>
public enum ColourOutputType
{
    /// <summary><c>path</c>: file paths.</summary>
    Path,

    /// <summary><c>line</c>: line numbers.</summary>
    Line,

    /// <summary><c>column</c>: column numbers.</summary>
    Column,

    /// <summary><c>match</c>: matched text.</summary>
    Match,

    /// <summary><c>highlight</c>: the rest of a matching line.</summary>
    Highlight,
}
