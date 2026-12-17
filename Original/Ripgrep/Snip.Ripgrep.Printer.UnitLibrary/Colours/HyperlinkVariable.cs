namespace Snip.Ripgrep.Printer.Colours;

/// <summary>The variables a <c>--hyperlink-format</c> string may hold, each written in braces.</summary>
public enum HyperlinkVariable
{
    /// <summary><c>{path}</c>: the file's absolute path, percent-encoded.</summary>
    Path,

    /// <summary><c>{line}</c>: the line number, or 1 when there is none.</summary>
    Line,

    /// <summary><c>{column}</c>: the column number, or 1 when there is none.</summary>
    Column,

    /// <summary><c>{host}</c>: the system's hostname.</summary>
    Host,

    /// <summary><c>{wslprefix}</c>: <c>wsl$/</c> and the WSL distribution's name, or nothing.</summary>
    WslPrefix,
}
