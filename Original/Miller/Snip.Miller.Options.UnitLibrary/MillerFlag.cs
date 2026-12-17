namespace Snip.Miller.Options;

/// <summary>One main flag: its name, its aliases and how it is parsed.</summary>
/// <param name="Name">The flag's name, such as <c>--icsv</c>.</param>
/// <param name="AltNames">The flag's aliases.</param>
/// <param name="Parse">Parses the flag and its arguments.</param>
internal sealed record MillerFlag(string Name, IReadOnlyList<string> AltNames, Func<MillerFlagInput, MillerFlagResult> Parse);
