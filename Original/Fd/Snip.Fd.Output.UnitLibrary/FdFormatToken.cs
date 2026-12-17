namespace Snip.Fd.Output;

/// <summary>What one fragment of a <c>--format</c> template prints.</summary>
public enum FdFormatToken
{
    /// <summary>Literal text, with <c>{{</c> and <c>}}</c> already turned into single braces.</summary>
    Text,

    /// <summary><c>{}</c>: the path.</summary>
    Path,

    /// <summary><c>{/}</c>: the last component of the path.</summary>
    Basename,

    /// <summary><c>{//}</c>: the parent directory.</summary>
    Parent,

    /// <summary><c>{.}</c>: the path without its extension.</summary>
    PathWithoutExtension,

    /// <summary><c>{/.}</c>: the last component without its extension.</summary>
    BasenameWithoutExtension,
}
