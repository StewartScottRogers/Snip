namespace Snip.Eza.Git.Files;

/// <summary>Tells the exceptions that mean a repository's files cannot be read, which no listing ends at.</summary>
public static class GitUnreadable
{
    private static readonly Type[] Types = [typeof(IOException), typeof(InvalidDataException), typeof(UnauthorizedAccessException)];

    /// <summary>Returns whether an exception says that a file is missing, malformed or not to be read.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool Is(Exception exception) => Array.Exists(Types, type => type.IsInstanceOfType(exception));
}
