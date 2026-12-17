namespace Snip.Eza.Render.Names;

/// <summary>The outcome of reading <c>EZA_ICON_SPACING</c>: the spaces between an icon and its name, or the error eza prints.</summary>
/// <param name="Spaces">The number of spaces; meaningful only when <see cref="Error"/> is <see langword="null"/>.</param>
/// <param name="Error">The message eza prints on standard error before exiting with <see cref="IconSpacing.InvalidValueExitCode"/>, or <see langword="null"/>.</param>
public readonly record struct IconSpacingResolution(uint Spaces, string? Error);
