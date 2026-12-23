namespace Snip.Miller.Options;

/// <summary>One of Miller's named colours.</summary>
/// <param name="Name">The name, such as <c>orchid</c>.</param>
/// <param name="Code">The 256-colour terminal code, 0 to 255.</param>
public sealed record MillerNamedColor(string Name, int Code);
