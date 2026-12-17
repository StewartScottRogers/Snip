namespace Snip.Ripgrep.Printer.Standard;

/// <summary>What ripgrep prints for each file searched.</summary>
public enum OutputMode
{
    /// <summary>The matching lines (the default).</summary>
    Standard,

    /// <summary><c>-c</c>: the number of matching lines.</summary>
    Count,

    /// <summary><c>--count-matches</c> (or <c>-c -o</c>): the number of matches.</summary>
    CountMatches,

    /// <summary><c>-l</c>: the path of each file with a match.</summary>
    FilesWithMatches,

    /// <summary><c>--files-without-match</c>: the path of each file without a match.</summary>
    FilesWithoutMatch,

    /// <summary><c>-q</c>: nothing.</summary>
    Quiet,
}
