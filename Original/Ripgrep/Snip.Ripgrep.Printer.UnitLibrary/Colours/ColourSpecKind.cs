namespace Snip.Ripgrep.Printer.Colours;

/// <summary>What a <c>--colors</c> spec changes, the second field of <c>type:spec:value</c>.</summary>
public enum ColourSpecKind
{
    /// <summary><c>none</c>: clears every colour and style.</summary>
    None,

    /// <summary><c>fg</c>: sets the foreground colour.</summary>
    Foreground,

    /// <summary><c>bg</c>: sets the background colour.</summary>
    Background,

    /// <summary><c>style</c>: turns one style attribute on or off.</summary>
    Style,
}
