using System.Text;
using Snip.Globset;

namespace Snip.Eza.Git.Status;

/// <summary>
/// Leaves out of an ignore file the lines eza 0.23.5 does not heed. Measured: a <c>!</c> line counts only when it holds a
/// wildcard or an earlier line of the same file ignores that very path or name, so <c>!u</c> alone in a folder's
/// <c>.gitignore</c> does not bring back what a file further up ignores, and <c>!dir/kept</c> does nothing after <c>dir/</c>.
/// </summary>
internal static class EffectiveIgnoreLines
{
    private static readonly char[] Wildcards = ['*', '?', '[', '\\'];

    /// <summary>Returns the file without the lines that do nothing.</summary>
    /// <param name="content">The ignore file's bytes.</param>
    /// <param name="ignoresCase">Whether letters match in either case.</param>
    /// <returns>The bytes of the lines that count, in order.</returns>
    public static byte[] Of(byte[] content, bool ignoresCase)
    {
        // Latin-1 maps each byte to one character and back, so a line that is not UTF-8 passes unchanged.
        string text = Encoding.Latin1.GetString(content);
        if (!text.Contains('!', StringComparison.Ordinal))
        {
            return content;
        }

        List<string> kept = [];
        List<string> ignored = [];
        foreach (string line in text.Split('\n'))
        {
            string pattern = line.TrimEnd('\r', ' ');
            if (!pattern.StartsWith('!'))
            {
                kept.Add(line);
                ignored.Add(pattern);
            }
            else if (BringsBack(pattern[1..], ignored, ignoresCase))
            {
                kept.Add(line);
            }
        }

        return Encoding.Latin1.GetBytes(string.Join('\n', kept));
    }

    private static bool BringsBack(string pattern, List<string> ignored, bool ignoresCase)
    {
        string path = pattern.Trim('/');
        return path.IndexOfAny(Wildcards) >= 0 || ignored.Exists(line => Covers(line, path, ignoresCase));
    }

    private static bool Covers(string line, string path, bool ignoresCase)
    {
        string pattern = line.StartsWith('#') ? string.Empty : line.Trim('/');
        return pattern.IndexOfAny(Wildcards) >= 0 ? Matches(line, path, ignoresCase) : pattern.Length > 0 && EndsAlike(pattern, path, ignoresCase);
    }

    // Whether the two are the same, or one ends in "/" and the other.
    private static bool EndsAlike(string first, string second, bool ignoresCase)
    {
        StringComparison comparison = ignoresCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return ("/" + first).EndsWith("/" + second, comparison) || ("/" + second).EndsWith("/" + first, comparison);
    }

    private static bool Matches(string line, string path, bool ignoresCase)
    {
        try
        {
            return GitignoreGlob.Parse(line, ignoresCase, GlobRules.Ripgrep16).IsMatch(path, isDirectory: true);
        }
        catch (GlobSyntaxException)
        {
            return false;
        }
    }
}
