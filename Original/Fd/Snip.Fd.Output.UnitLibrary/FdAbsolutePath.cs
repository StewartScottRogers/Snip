namespace Snip.Fd.Output;

/// <summary>
/// Builds the absolute search path fd prints results under with <c>-a</c>: the search path joined
/// to the current directory, with <c>.</c> and <c>..</c> components resolved and every separator
/// the native one (<c>-a -t d sub src/</c> prints <c>&lt;current directory&gt;\src\sub\</c> on Windows).
/// </summary>
public static class FdAbsolutePath
{
    /// <summary>Resolves a search path against the current directory.</summary>
    /// <param name="currentDirectory">The absolute current directory.</param>
    /// <param name="searchPath">The search path as given, relative or absolute.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <returns>The absolute, lexically normalised search path.</returns>
    public static string Resolve(string currentDirectory, string searchPath, char nativeSeparator)
    {
        ArgumentNullException.ThrowIfNull(currentDirectory);
        ArgumentNullException.ThrowIfNull(searchPath);
        string joined = IsAbsolute(searchPath, nativeSeparator)
            ? searchPath
            : currentDirectory + nativeSeparator + searchPath;
        int rootLength = RootLength(joined, nativeSeparator);
        List<string> components = [];
        foreach (string component in joined[rootLength..].Split(['/', nativeSeparator]))
        {
            AddComponent(components, component);
        }

        string root = rootLength == 0 ? string.Empty : joined[..(rootLength - 1)] + nativeSeparator;
        return root + string.Join(nativeSeparator, components);
    }

    private static bool IsAbsolute(string path, char nativeSeparator) => RootLength(path, nativeSeparator) > 0;

    private static int RootLength(string path, char nativeSeparator)
    {
        if (path.Length > 0 && FdPathText.IsSeparator(path[0], nativeSeparator))
        {
            return 1;
        }

        return HasDriveRoot(path, nativeSeparator) ? 3 : 0;
    }

    private static bool HasDriveRoot(string path, char nativeSeparator) =>
        nativeSeparator == '\\' && path.Length > 2 && path[1] == ':' && FdPathText.IsSeparator(path[2], nativeSeparator);

    private static void AddComponent(List<string> components, string component)
    {
        if (string.Equals(component, "..", StringComparison.Ordinal))
        {
            RemoveLast(components);
        }
        else if (component.Length > 0 && !string.Equals(component, ".", StringComparison.Ordinal))
        {
            components.Add(component);
        }
    }

    private static void RemoveLast(List<string> components)
    {
        if (components.Count > 0)
        {
            components.RemoveAt(components.Count - 1);
        }
    }
}
