namespace Snip.RustRegex.Structure;

/// <summary>The regex crate's flags that change what a pattern matches, as set at its start or by <c>(?flags)</c>.</summary>
/// <param name="IgnoresCase"><c>i</c>: letters match in either case.</param>
/// <param name="IsMultiline"><c>m</c>: <c>^</c> and <c>$</c> match at the ends of each line.</param>
/// <param name="IsDotAll"><c>s</c>: <c>.</c> matches a line feed.</param>
/// <param name="IsExtended"><c>x</c>: white space and comments are passed over.</param>
/// <param name="IsUnicode"><c>u</c>: classes hold characters, not bytes.</param>
public readonly record struct RustSyntaxFlags(bool IgnoresCase, bool IsMultiline, bool IsDotAll, bool IsExtended, bool IsUnicode)
{
    /// <summary>The flags after <c>(?on-off)</c>.</summary>
    /// <param name="written">What is between the question mark and the end of the flags.</param>
    internal RustSyntaxFlags With(string written)
    {
        string[] sides = written.Split('-', 2);
        return new RustSyntaxFlags(
            Apply(sides, 'i', IgnoresCase),
            Apply(sides, 'm', IsMultiline),
            Apply(sides, 's', IsDotAll),
            Apply(sides, 'x', IsExtended),
            Apply(sides, 'u', IsUnicode));
    }

    private static bool Apply(string[] sides, char flag, bool current)
    {
        bool isCleared = sides.Length > 1 && sides[1].Contains(flag);
        return !isCleared && (current || sides[0].Contains(flag));
    }
}
