namespace Snip.Bat.Themes.Selection;

/// <summary>When bat asks for the colour scheme under <c>--theme=auto</c>, bat's <c>DetectColorScheme</c>.</summary>
public enum ColourSchemeDetection
{
    /// <summary><c>auto</c>: ask the terminal only when standard output is one.</summary>
    Auto,

    /// <summary><c>auto:always</c>: ask the terminal even when standard output is not one.</summary>
    Always,

    /// <summary><c>auto:system</c>: read the operating system's setting, which bat supports only on macOS.</summary>
    System,
}
