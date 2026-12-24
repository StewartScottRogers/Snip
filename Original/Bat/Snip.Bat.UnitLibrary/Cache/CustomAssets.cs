namespace Snip.Bat.Cache;

/// <summary>What the cache holds.</summary>
/// <param name="Blank">Whether the built-in syntaxes and themes are left out (<c>--blank</c>).</param>
/// <param name="Themes">The user's own themes, each name once.</param>
/// <param name="Syntaxes">The user's own syntaxes, earliest first: a later one wins.</param>
internal sealed record CustomAssets(bool Blank, IReadOnlyList<CustomAsset> Themes, IReadOnlyList<CustomAsset> Syntaxes)
{
    /// <summary>The most syntaxes, and the most themes, a cache holds.</summary>
    public const int MostOfAKind = 1000;

    /// <summary>The most characters their texts come to.</summary>
    public const int MostCharacters = 16 * 1024 * 1024;

    /// <summary>Whether a name may be printed: one with a control character could change what the terminal shows.</summary>
    /// <param name="name">A syntax's or theme's name, or a file extension.</param>
    /// <returns><see langword="true"/> without a control character.</returns>
    public static bool IsPrintable(string name) => !name.Any(char.IsControl);
}
