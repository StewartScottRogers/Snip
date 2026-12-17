namespace Snip.Eza.Render.Colours.Theme;

/// <summary>The values of eza's <c>--color</c> (or <c>--colour</c>) option: when to colour the output.</summary>
public enum ColourWhen
{
    /// <summary><c>--color=auto</c>, eza's default: colour only a terminal, and only while <c>NO_COLOR</c> is unset.</summary>
    Auto,

    /// <summary><c>--color=always</c>: colour whatever the output is and whatever <c>NO_COLOR</c> holds.</summary>
    Always,

    /// <summary><c>--color=never</c>: never colour.</summary>
    Never,
}
