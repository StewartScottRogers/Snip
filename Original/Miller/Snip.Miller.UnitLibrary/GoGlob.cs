using System.Buffers;
using System.Text;
using Snip.Miller.Verbs.Output;

namespace Snip.Miller;

/// <summary>
/// Go's <c>filepath.Glob</c> on Windows, which mlr.exe expands its arguments with. Follows go1.26.10's <c>src/path/filepath/match.go</c>
/// (BSD-3-Clause, Copyright 2010 The Go Authors).
/// </summary>
internal static class GoGlob
{
    private static readonly SearchValues<char> Wildcards = SearchValues.Create("*?[");

    /// <summary>Finds what a pattern matches.</summary>
    /// <param name="pattern">The pattern, whose folder parts may hold wildcards too.</param>
    /// <param name="namesInFolder">Gives the names of the files and folders in a folder, or <see langword="null"/> when it cannot be listed.</param>
    /// <returns>
    /// The paths, folder by folder and in the order of their UTF-8 bytes in each, written as Go's <c>filepath.Join</c> writes them (<c>./sub/*</c> gives
    /// <c>sub\a</c>). None when the pattern has no wildcard, is malformed or matches nothing.
    /// </returns>
    public static IReadOnlyList<string> Expand(string pattern, Func<string, IReadOnlyList<string>?> namesInFolder)
    {
        Stack<string> parts = new();
        IReadOnlyList<string>? matches = SplitAtWildcards(pattern, parts) is string folder ? [folder] : [];
        while (matches is not null && parts.TryPop(out string? part))
        {
            matches = MatchesIn(matches, Encoding.UTF8.GetBytes(part), namesInFolder);
        }

        return matches ?? [];
    }

    /// <summary>Gives the first folder to list, and puts the parts to match below it on a stack; <see langword="null"/> when there are none or one is malformed.</summary>
    private static string? SplitAtWildcards(string pattern, Stack<string> parts)
    {
        string folder = pattern;
        int volumeLength = 0;
        while (folder.AsSpan(volumeLength).ContainsAny(Wildcards))
        {
            if (GoFileNamePattern.Matches(Encoding.UTF8.GetBytes(folder), default) is null)
            {
                return null;
            }

            (folder, volumeLength, string part) = Split(folder);
            parts.Push(part);
        }

        return parts.Count == 0 ? null : folder;
    }

    /// <summary>Gives what matches one part of the pattern in each folder, or <see langword="null"/> when the part turns out to be malformed.</summary>
    private static List<string>? MatchesIn(IReadOnlyList<string> folders, byte[] part, Func<string, IReadOnlyList<string>?> namesInFolder)
    {
        List<string> matches = [];
        foreach (string folder in folders)
        {
            foreach ((string name, byte[] utf8) in InByteOrder(namesInFolder(folder) ?? []))
            {
                bool? isMatch = GoFileNamePattern.Matches(part, utf8);
                if (isMatch is null)
                {
                    return null;
                }

                if (isMatch.Value)
                {
                    matches.Add(Join(folder, name));
                }
            }
        }

        return matches;
    }

    private static List<(string Name, byte[] Utf8)> InByteOrder(IReadOnlyList<string> names)
    {
        List<(string Name, byte[] Utf8)> sorted = [.. names.Select(name => (name, Encoding.UTF8.GetBytes(name)))];
        sorted.Sort((left, right) => left.Utf8.AsSpan().SequenceCompareTo(right.Utf8));
        return sorted;
    }

    /// <summary>Joins as Go does; a folder that is a separator alone stays the root of the drive, and does not start a network path.</summary>
    private static string Join(string folder, string name) =>
        folder is "\\" or "/" ? "\\" + name : GoFilePath.Join(folder, name);

    /// <summary>Splits off the last part of a path, and gives the folder as Go lists it, with how much of it is the volume, where <c>?</c> is no wildcard.</summary>
    private static (string Folder, int VolumeLength, string Part) Split(string path)
    {
        int volumeLength = VolumeLength(path);
        int partStart = Math.Max(volumeLength, path.AsSpan().LastIndexOfAny('\\', '/') + 1);
        string folder = path[..partStart];
        string part = path[partStart..];
        if (folder.Length == 0)
        {
            return (".", 0, part);
        }

        if (folder.Length > volumeLength + 1)
        {
            return (folder[..^1], volumeLength, part);
        }

        // Nothing but the volume: C: is the current folder of that drive, and C:\ its root.
        return (folder.EndsWith(':') ? folder + "." : folder, folder.Length, part);
    }

    /// <summary>Gives the length of a drive (<c>C:</c>), a network share (<c>\\server\share</c>) or a device (<c>\\?\C:</c>) at the start of a path.</summary>
    private static int VolumeLength(string path)
    {
        if (path.Length > 1 && path[1] == ':')
        {
            return 2;
        }

        ReadOnlySpan<char> root = Path.GetPathRoot(path.AsSpan());
        return Path.EndsInDirectorySeparator(root) ? root.Length - 1 : root.Length;
    }
}
