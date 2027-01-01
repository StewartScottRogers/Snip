namespace Snip.Bat.ColourSchemes;

/// <summary>What a readable preferences file says of the appearance.</summary>
/// <param name="Value">The string <c>AppleInterfaceStyle</c> holds, or <see langword="null"/> when the key is absent or holds no string.</param>
internal readonly record struct AppearanceStyle(string? Value)
{
    /// <summary>The preference's key.</summary>
    public const string Key = "AppleInterfaceStyle";
}
