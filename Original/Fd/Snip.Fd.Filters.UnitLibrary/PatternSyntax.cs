namespace Snip.Fd.Filters;

/// <summary>How fd reads its search patterns. With <c>-p</c>, the name is the whole path.</summary>
public enum PatternSyntax
{
    /// <summary>A regular expression searched for anywhere in the name (fd's default).</summary>
    Regex,

    /// <summary>A glob matched against the whole name (fd's <c>-g</c>).</summary>
    Glob,

    /// <summary>A literal string searched for anywhere in the name (fd's <c>-F</c>).</summary>
    FixedString,

    /// <summary>A literal string that must be the whole name (fd's <c>--exact</c>).</summary>
    Exact,
}
