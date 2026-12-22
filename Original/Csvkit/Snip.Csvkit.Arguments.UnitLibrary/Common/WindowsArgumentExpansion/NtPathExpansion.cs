using System.Text.RegularExpressions;

namespace Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

/// <summary>CPython 3.14.11's <c>ntpath.expanduser</c> and <c>ntpath.expandvars</c> (<c>Lib/ntpath.py</c> lines 345-467).</summary>
/// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/> when it is unset.</param>
internal sealed class NtPathExpansion(Func<string, string?> readEnvironmentVariable)
{
    // _varpattern (line 405), with Python's ASCII \w written out and what repl (lines 440-465) decides made part of
    // the pattern: only a finished reference has a name. An unfinished one still takes the text it did in Python.
    private static readonly Regex VariablePattern = new(
        @"'[^']*'?|(?<doubled>%%|\$\$)|%(?<name>[^%]+)%|%[^%]*|\$\{(?<name>[^}]*)\}|\$\{[^}]*|\$(?<name>[-A-Za-z0-9_]+)",
        RegexOptions.CultureInvariant);

    /// <summary>Replaces a leading <c>~</c> or <c>~user</c> with that user's profile directory, when it is known.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The expanded path, or <paramref name="path"/>.</returns>
    public string ExpandUser(string path)
    {
        if (!path.StartsWith('~') || ReadUserHome() is not string home)
        {
            return path;
        }

        int separator = path.IndexOfAny(['\\', '/']);
        int userEnd = separator < 0 ? path.Length : separator;
        return userEnd == 1
            ? home + path[1..]
            : ReadHomeOf(path[1..userEnd], home) is string userHome ? userHome + path[userEnd..] : path;
    }

    /// <summary>
    /// Replaces <c>$name</c>, <c>${name}</c> and <c>%name%</c> with the variable's value, <c>$$</c> with
    /// <c>$</c> and <c>%%</c> with <c>%</c>. Text in single quotes and unset variables stay as they are.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The expanded path.</returns>
    public string ExpandVariables(string path) => VariablePattern.Replace(path, ExpandMatch);

    private string? ReadUserHome() =>
        readEnvironmentVariable("USERPROFILE")
        ?? (readEnvironmentVariable("HOMEPATH") is string homePath
            ? NtPath.Join(readEnvironmentVariable("HOMEDRIVE") ?? string.Empty, homePath)
            : null);

    // Profiles sit side by side, named by user, so another user's is guessed from the current one's.
    private string? ReadHomeOf(string user, string currentHome)
    {
        string? currentUser = readEnvironmentVariable("USERNAME");
        if (user == currentUser)
        {
            return currentHome;
        }

        (string profiles, string profileName) = NtPath.Split(currentHome);
        return currentUser == profileName ? NtPath.Join(profiles, user) : null;
    }

    private string ExpandMatch(Match match)
    {
        if (match.Groups["doubled"].Success)
        {
            return match.Value[..1];
        }

        Group name = match.Groups["name"];
        return name.Success ? readEnvironmentVariable(name.Value) ?? match.Value : match.Value;
    }
}
