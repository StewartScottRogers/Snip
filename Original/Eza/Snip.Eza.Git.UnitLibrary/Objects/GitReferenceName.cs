namespace Snip.Eza.Git.Objects;

/// <summary>The rules a ref's name keeps, so that one a file names cannot lead out of the git directory.</summary>
internal static class GitReferenceName
{
    private const string ForbiddenCharacters = " ~^:?*[\\\u007f";
    private static readonly string[] ForbiddenParts = ["..", "@{", "//", "/.", "./"];
    private static readonly string[] ShortenedPrefixes = ["refs/heads/", "refs/tags/", "refs/remotes/", "refs/"];

    /// <summary>Returns whether a name is a full ref name git accepts, such as <c>refs/heads/main</c>.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsValid(string name) =>
        name.StartsWith("refs/", StringComparison.Ordinal)
        && !name.Any(IsForbidden)
        && !ForbiddenParts.Any(part => (name + "/").Contains(part, StringComparison.Ordinal))
        && !name.Split('/').Any(part => part.EndsWith(".lock", StringComparison.Ordinal));

    /// <summary>Returns the name eza shows for a ref: without <c>refs/heads/</c>, <c>refs/tags/</c>, <c>refs/remotes/</c> or <c>refs/</c>.</summary>
    /// <param name="name">A valid full name.</param>
    /// <returns>The short name.</returns>
    public static string Shorten(string name) =>
        name[ShortenedPrefixes.First(prefix => name.StartsWith(prefix, StringComparison.Ordinal)).Length..];

    private static bool IsForbidden(char character) => character < ' ' || ForbiddenCharacters.Contains(character, StringComparison.Ordinal);
}
