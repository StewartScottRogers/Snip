namespace Snip.Eza.Render.Names;

/// <summary>The resolved options that shape a name cell.</summary>
/// <param name="ShowIcons">Whether icons are shown (<c>--icons</c>, after <see cref="DisplayWhenChoice"/>).</param>
/// <param name="IconSpacing">The spaces between an icon and the name (<c>EZA_ICON_SPACING</c>, after <see cref="Names.IconSpacing"/>).</param>
/// <param name="Classify">Whether the <c>-F</c> mark is shown (<c>-F</c>/<c>--classify</c>, after <see cref="DisplayWhenChoice"/>).</param>
/// <param name="Quote">Whether names are quoted (<see langword="false"/> under <c>--no-quotes</c>).</param>
/// <param name="Hyperlink">Whether the name is a terminal hyperlink (<c>--hyperlink</c>, after <see cref="DisplayWhenChoice"/>).</param>
/// <param name="Absolute">Which path replaces the name (<c>--absolute</c>).</param>
public sealed record NameSettings(bool ShowIcons, uint IconSpacing, bool Classify, bool Quote, bool Hyperlink, AbsoluteMode Absolute)
{
    /// <summary>Gets whether <c>--short-nix</c> abbreviates Nix store hashes (<see cref="NixStoreName"/>).</summary>
    public bool ShortNix { get; init; }

    /// <summary>Gets whether standard output is a terminal, where C1 controls are escaped as C0 controls are (ADR-0415).</summary>
    public bool OutputIsTerminal { get; init; }

    /// <summary>Gets eza's settings with no name option given: no icon, one space of icon spacing, no mark, quoting on, no hyperlink, no absolute path.</summary>
    public static NameSettings Default { get; } = new(false, 1, false, true, false, AbsoluteMode.Off);
}
