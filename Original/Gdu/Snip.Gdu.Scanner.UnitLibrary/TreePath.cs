using System.Text;

namespace Snip.Gdu.Scanner;

/// <summary>Joins the path of an item from the names that lead to it, for a tree read from a file, where a path kept for every item could need far more memory than the file.</summary>
internal static class TreePath
{
    /// <summary>Joins names below a path, with a separator before each unless what is before it is empty or ends in one.</summary>
    /// <param name="top">The path the names lie below.</param>
    /// <param name="names">The names, the one directly below <paramref name="top"/> first.</param>
    /// <param name="separator">The separator between names in a path.</param>
    /// <returns>The path.</returns>
    public static string Join(string top, IEnumerable<string> names, char separator)
    {
        StringBuilder path = new(top);
        foreach (string name in names)
        {
            if (path.Length > 0 && path[^1] != separator)
            {
                path.Append(separator);
            }

            path.Append(name);
        }

        return path.ToString();
    }
}
