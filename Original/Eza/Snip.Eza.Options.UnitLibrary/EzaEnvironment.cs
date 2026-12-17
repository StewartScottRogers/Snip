namespace Snip.Eza.Options;

/// <summary>The environment variables eza 0.23.5 reads, as their raw text; each <c>EZA_</c> variable falls back to its <c>EXA_</c> counterpart when unset.</summary>
public sealed record EzaEnvironment
{
    /// <summary><c>COLUMNS</c>: the terminal width for the grid, or <see langword="null"/>.</summary>
    public string? Columns { get; init; }

    /// <summary><c>NO_COLOR</c>: set (whatever its value) turns colours off, or <see langword="null"/>.</summary>
    public string? NoColor { get; init; }

    /// <summary><c>LS_COLORS</c>: the colour scheme, or <see langword="null"/>.</summary>
    public string? LsColors { get; init; }

    /// <summary><c>EZA_COLORS</c> (or <c>EXA_COLORS</c>): eza's colour scheme, or <see langword="null"/>.</summary>
    public string? EzaColors { get; init; }

    /// <summary><c>EZA_STRICT</c> (or <c>EXA_STRICT</c>) is set, even to an empty string: conflicting options exit 3.</summary>
    public bool Strict { get; init; }

    /// <summary><c>EZA_ICONS_AUTO</c> (or <c>EXA_ICONS_AUTO</c>): icons as <c>--icons=auto</c> unless <c>--icons</c> is given, or <see langword="null"/>.</summary>
    public string? IconsAuto { get; init; }

    /// <summary><c>EZA_ICON_SPACING</c> (or <c>EXA_ICON_SPACING</c>): spaces between an icon and its name, or <see langword="null"/>.</summary>
    public string? IconSpacing { get; init; }

    /// <summary><c>EZA_GRID_ROWS</c> (or <c>EXA_GRID_ROWS</c>): the minimum rows for the grid-details view, or <see langword="null"/>.</summary>
    public string? GridRows { get; init; }

    /// <summary><c>EZA_STDIN_SEPARATOR</c> (or <c>EXA_STDIN_SEPARATOR</c>): the separator of file names read from standard input, or <see langword="null"/>.</summary>
    public string? StdinSeparator { get; init; }

    /// <summary><c>EZA_MIN_LUMINANCE</c> (or <c>EXA_MIN_LUMINANCE</c>): the minimum luminance for <c>--color-scale</c>, or <see langword="null"/>.</summary>
    public string? MinLuminance { get; init; }

    /// <summary><c>EZA_OVERRIDE_GIT</c> (or <c>EXA_OVERRIDE_GIT</c>): overrides <c>--git</c> and <c>--git-repos</c>, or <see langword="null"/>.</summary>
    public string? OverrideGit { get; init; }

    /// <summary>Reads every variable through the lookup.</summary>
    /// <param name="lookup">Returns a variable's value, or <see langword="null"/> when it is unset.</param>
    /// <returns>The variables.</returns>
    public static EzaEnvironment Read(Func<string, string?> lookup)
    {
        ArgumentNullException.ThrowIfNull(lookup);
        string? Eza(string name) => lookup($"EZA_{name}") ?? lookup($"EXA_{name}");
        return new EzaEnvironment
        {
            Columns = lookup("COLUMNS"),
            NoColor = lookup("NO_COLOR"),
            LsColors = lookup("LS_COLORS"),
            EzaColors = Eza("COLORS"),
            Strict = Eza("STRICT") is not null,
            IconsAuto = Eza("ICONS_AUTO"),
            IconSpacing = Eza("ICON_SPACING"),
            GridRows = Eza("GRID_ROWS"),
            StdinSeparator = Eza("STDIN_SEPARATOR"),
            MinLuminance = Eza("MIN_LUMINANCE"),
            OverrideGit = Eza("OVERRIDE_GIT"),
        };
    }
}
