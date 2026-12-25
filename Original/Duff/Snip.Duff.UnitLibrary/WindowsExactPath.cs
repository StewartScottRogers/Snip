namespace Snip.Duff;

/// <summary>
/// Writes a path so that Windows opens the file of exactly that name (ADR-0382). Windows drops dots and spaces from the
/// end of a name it is given, so <c>a.</c> opens <c>a</c>, and takes <c>NUL</c> for a device; behind <c>\\?\</c> it
/// changes nothing, so <c>/</c>, <c>.</c>, <c>..</c> and what a path starts from are worked out here.
/// </summary>
internal static class WindowsExactPath
{
    private const string ExactPrefix = @"\\?\";

    // The prefixes, once / is \, that name the same devices as \\?\ does.
    private static readonly string[] DevicePrefixes = [ExactPrefix, @"\\.\", @"\??\"];

    /// <summary>Returns the full path, behind <c>\\?\</c>, of what <paramref name="path"/> names.</summary>
    /// <param name="path">A path, relative to the current directory unless it says otherwise.</param>
    /// <returns>The path to give to Windows; never one to print.</returns>
    public static string Of(string path)
    {
        string full = AddStart(path.Replace('/', '\\'));
        string root = Path.GetPathRoot(full)!;
        List<string> names = [];
        foreach (string name in full[root.Length..].Split('\\'))
        {
            AddName(names, name);
        }

        string exact = Path.Join(root, string.Join('\\', names));

        // A last \ stays, because Windows then finds a directory only.
        return full.EndsWith('\\') && !exact.EndsWith('\\') ? exact + '\\' : exact;
    }

    private static void AddName(List<string> names, string name)
    {
        if (name == "..")
        {
            int last = Math.Max(names.Count - 1, 0);
            names.RemoveRange(last, names.Count - last);
        }
        else if (name.Length > 0 && name != ".")
        {
            names.Add(name);
        }
    }

    private static string AddStart(string path)
    {
        if (Array.Exists(DevicePrefixes, prefix => path.StartsWith(prefix, StringComparison.Ordinal)))
        {
            return ExactPrefix + path[ExactPrefix.Length..];
        }

        if (path.StartsWith(@"\\", StringComparison.Ordinal))
        {
            return ExactPrefix + @"UNC\" + path[2..];
        }

        // No root is a relative path, \ the current drive's root, and C: the current directory of that drive.
        string root = Path.GetPathRoot(path) ?? string.Empty;
        return root.Length switch
        {
            0 => AddStart(Environment.CurrentDirectory + '\\' + path),
            1 or 2 => AddStart(Path.GetFullPath(root) + '\\' + path[root.Length..]),
            _ => ExactPrefix + path,
        };
    }
}
