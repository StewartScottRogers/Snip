namespace Snip.Eza.Listing;

/// <summary>What a path leads to once its links are followed.</summary>
/// <param name="Path">The full path with no link in it, or, when <paramref name="IsBroken"/>, as it was given.</param>
/// <param name="EndsInLink">Whether the path's last name is a link itself.</param>
/// <param name="IsBroken">Whether a link in it leads nowhere, in a loop, or to a network share from a local path.</param>
internal readonly record struct EzaRealPath(string Path, bool EndsInLink, bool IsBroken);
