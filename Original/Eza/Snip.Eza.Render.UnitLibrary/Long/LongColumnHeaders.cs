namespace Snip.Eza.Render.Long;

/// <summary>The header text and alignment eza 0.23.5 gives each long-view column, as measured.</summary>
public static class LongColumnHeaders
{
    /// <summary>The header of the file name, which always ends a header line.</summary>
    public const string NameHeader = "Name";

    private static readonly Dictionary<LongColumn, string> Headers = new()
    {
        [LongColumn.Inode] = "inode",
        [LongColumn.Octal] = "Octal",
        [LongColumn.Permissions] = "Permissions",
        [LongColumn.Links] = "Links",
        [LongColumn.Size] = "Size",
        [LongColumn.Language] = "Language",
        [LongColumn.CodeLines] = "Code",
        [LongColumn.CodePercent] = "Code %",
        [LongColumn.Blocks] = "Blocksize",
        [LongColumn.User] = "User",
        [LongColumn.Group] = "Group",
        [LongColumn.Flags] = "Flags",
        [LongColumn.SecurityContext] = "Security Context",
        [LongColumn.Modified] = "Date Modified",
        [LongColumn.Changed] = "Date Changed",
        [LongColumn.Created] = "Date Created",
        [LongColumn.Accessed] = "Date Accessed",
        [LongColumn.Git] = "Git",
        [LongColumn.GitRepo] = "Git Repo",
    };

    private static readonly HashSet<LongColumn> RightAligned =
    [
        LongColumn.Inode, LongColumn.Links, LongColumn.Size, LongColumn.CodeLines, LongColumn.CodePercent, LongColumn.Blocks, LongColumn.Git,
    ];

    /// <summary>The text <c>-h</c>/<c>--header</c> prints above a column.</summary>
    /// <param name="column">The column.</param>
    /// <param name="windows">Whether the listing is of Windows attributes, whose column eza heads <c>Mode</c>.</param>
    /// <returns>The header text.</returns>
    public static string Header(LongColumn column, bool windows) =>
        windows && column == LongColumn.Permissions ? "Mode" : Headers[column];

    /// <summary>Whether eza right-aligns the column's cells (the numbers and the Git status).</summary>
    /// <param name="column">The column.</param>
    /// <returns><see langword="true"/> for inode, links, size, code lines, code share, blocks and Git; otherwise <see langword="false"/>.</returns>
    public static bool IsRightAligned(LongColumn column) =>
        RightAligned.Contains(column);
}
