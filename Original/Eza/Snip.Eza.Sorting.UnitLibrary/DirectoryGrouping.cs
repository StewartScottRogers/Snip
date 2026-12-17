namespace Snip.Eza.Sorting;

/// <summary>Where directories go relative to other entries.</summary>
public enum DirectoryGrouping
{
    /// <summary>Directories are sorted among the other entries.</summary>
    None,

    /// <summary>Directories come first (<c>--group-directories-first</c>).</summary>
    First,

    /// <summary>Directories come last (<c>--group-directories-last</c>).</summary>
    Last,
}
