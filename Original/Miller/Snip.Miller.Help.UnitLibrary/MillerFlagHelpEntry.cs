namespace Snip.Miller.Help;

/// <summary>What a section of <c>mlr help flags</c> prints about one main flag: <paramref name="PaddedNames"/>, which mlr colours, then <paramref name="Description"/>.</summary>
/// <param name="Name">The flag's first name.</param>
/// <param name="PaddedNames">All its names and its argument, with the spaces up to the description when that starts on the same line.</param>
/// <param name="Description">Its wrapped description, after a line feed when the names take the whole first line; it ends in a line feed.</param>
public sealed record MillerFlagHelpEntry(string Name, string PaddedNames, string Description);
