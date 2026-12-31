namespace Snip.Diff.Comparison;

/// <summary>What two lines may differ in and still count as equal.</summary>
[Flags]
public enum LineIgnore
{
    /// <summary>Nothing: lines are equal when their bytes are.</summary>
    None = 0,

    /// <summary>The case of letters, as <c>-i</c>.</summary>
    Case = 1,

    /// <summary>All white space, as <c>-w</c>.</summary>
    AllSpace = 2,

    /// <summary>How much white space stands where some does, and any at the end, as <c>-b</c>.</summary>
    SpaceChange = 4,

    /// <summary>White space at the end, as <c>-Z</c>.</summary>
    TrailingSpace = 8,

    /// <summary>Whether a tab or the spaces to the next tab stop stand there, as <c>-E</c>.</summary>
    TabExpansion = 16,

    /// <summary>Whether the last line has a newline, as the ed formats do, which read whole lines.</summary>
    MissingNewline = 32,
}
