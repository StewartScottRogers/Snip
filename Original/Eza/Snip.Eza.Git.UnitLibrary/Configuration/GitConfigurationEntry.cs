namespace Snip.Eza.Git.Configuration;

/// <summary>One setting of a git configuration file.</summary>
/// <param name="Section">The section's name in lower case.</param>
/// <param name="Subsection">The subsection's name as written, or empty.</param>
/// <param name="Name">The setting's name in lower case.</param>
/// <param name="Value">The value, or <see langword="null"/> for a name with no <c>=</c>, which means true.</param>
internal sealed record GitConfigurationEntry(string Section, string Subsection, string Name, string? Value);
