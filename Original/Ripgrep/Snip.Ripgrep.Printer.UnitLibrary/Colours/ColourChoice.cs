namespace Snip.Ripgrep.Printer.Colours;

/// <summary>The value of rg's <c>--color</c> flag.</summary>
public enum ColourChoice
{
    /// <summary><c>never</c>: no colour and no hyperlinks.</summary>
    Never,

    /// <summary><c>auto</c>: colour when standard output is a terminal the environment allows colour on.</summary>
    Auto,

    /// <summary><c>always</c>: colour whatever standard output is.</summary>
    Always,

    /// <summary><c>ansi</c>: colour with ANSI escape sequences whatever standard output is.</summary>
    Ansi,
}
