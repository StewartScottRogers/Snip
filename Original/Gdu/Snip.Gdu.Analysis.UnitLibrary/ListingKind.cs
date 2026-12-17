namespace Snip.Gdu.Analysis;

/// <summary>Which of gdu's non-interactive reports a listing is, which decides how each line is printed.</summary>
public enum ListingKind
{
    /// <summary>The root directory's direct children (gdu's <c>showDir</c>, one line with the flag each).</summary>
    DirectoryChildren,

    /// <summary>The largest files of the tree with their absolute paths (gdu's <c>printTopFiles</c>, <c>--top</c>).</summary>
    TopFiles,

    /// <summary>The root and every item to a depth with their paths (gdu's <c>printDirWithDepth</c>, <c>--depth</c>).</summary>
    ItemsToDepth,

    /// <summary>The root's total alone (gdu's <c>printTotalItem</c>, <c>--summarize</c> or a file root).</summary>
    Total,
}
