namespace Snip.Bat.Themes.Selection;

/// <summary>What a <c>--theme</c> value asks for, the cases of bat's <c>ThemePreference</c>.</summary>
public enum ThemePreferenceKind
{
    /// <summary><c>auto</c>, <c>auto:always</c> or <c>auto:system</c>: choose by the detected colour scheme.</summary>
    Auto,

    /// <summary>A theme name, or <c>default</c>.</summary>
    Fixed,

    /// <summary><c>dark</c>: use <c>--theme-dark</c>, else the default dark theme.</summary>
    Dark,

    /// <summary><c>light</c>: use <c>--theme-light</c>, else the default light theme.</summary>
    Light,
}
