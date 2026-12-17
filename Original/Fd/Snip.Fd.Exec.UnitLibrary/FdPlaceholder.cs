namespace Snip.Fd.Exec;

/// <summary>A placeholder in an fd <c>--exec</c> or <c>--exec-batch</c> command, replaced by part of a result's path.</summary>
public enum FdPlaceholder
{
    /// <summary><c>{}</c>: the path as fd found it.</summary>
    Path,

    /// <summary><c>{/}</c>: the path's last component, its file name.</summary>
    Basename,

    /// <summary><c>{//}</c>: the path's parent directory, <c>.</c> when it has none written.</summary>
    Parent,

    /// <summary><c>{.}</c>: the path without its extension, with any leading <c>./</c> removed.</summary>
    PathWithoutExtension,

    /// <summary><c>{/.}</c>: the file name without its extension.</summary>
    BasenameWithoutExtension,
}
