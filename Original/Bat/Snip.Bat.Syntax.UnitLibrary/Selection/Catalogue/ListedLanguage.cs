namespace Snip.Bat.Syntax.Selection.Catalogue;

/// <summary>One syntax of bat's <c>--list-languages</c>.</summary>
/// <param name="Name">The syntax's name.</param>
/// <param name="FilePatterns">The extensions and file names that select the syntax, then the globs mapped to it.</param>
public sealed record ListedLanguage(string Name, IReadOnlyList<string> FilePatterns);
