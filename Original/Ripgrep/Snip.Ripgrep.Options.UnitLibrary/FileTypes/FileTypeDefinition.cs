namespace Snip.Ripgrep.Options.FileTypes;

/// <summary>A file type: a name and the globs of its files.</summary>
/// <param name="Name">The name <c>-t</c> takes.</param>
/// <param name="Globs">The globs, in the order they were defined.</param>
public sealed record FileTypeDefinition(string Name, IReadOnlyList<string> Globs);
