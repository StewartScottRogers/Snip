namespace Snip.Bat.Wildcards;

/// <summary>An entry of a directory.</summary>
/// <param name="Name">Its name.</param>
/// <param name="IsDirectory">Whether it is a directory, or a link that leads to one.</param>
internal sealed record WildcardEntry(string Name, bool IsDirectory);
