using System.Text;

namespace Snip.Eza.Git.Objects;

/// <summary>Parses a commit's tree id and a tree's entries from their object content.</summary>
public static class GitObjectParser
{
    private const int HexIdLength = 40;
    private const int IdLength = 20;
    private const int MaximumModeLength = 6;

    /// <summary>Returns the tree id from a commit's first line, "tree &lt;id&gt;".</summary>
    /// <param name="commitContent">The commit object's content.</param>
    /// <returns>The tree id as 40 hex digits.</returns>
    /// <exception cref="InvalidDataException">The commit does not start with a tree line.</exception>
    public static string ReadCommitTreeId(byte[] commitContent)
    {
        ArgumentNullException.ThrowIfNull(commitContent);
        ReadOnlySpan<byte> prefix = "tree "u8;
        return commitContent.Length >= prefix.Length + HexIdLength && commitContent.AsSpan().StartsWith(prefix)
            ? Encoding.ASCII.GetString(commitContent, prefix.Length, HexIdLength)
            : throw new InvalidDataException("Commit does not start with a tree line.");
    }

    /// <summary>Parses a tree's entries: each "&lt;octal mode&gt; &lt;name&gt;\0" followed by a 20-byte id.</summary>
    /// <param name="treeContent">The tree object's content.</param>
    /// <returns>The entries, in the tree's order.</returns>
    /// <exception cref="InvalidDataException">An entry is cut short or has no mode.</exception>
    public static IReadOnlyList<GitTreeEntry> ParseTree(byte[] treeContent)
    {
        ArgumentNullException.ThrowIfNull(treeContent);
        List<GitTreeEntry> entries = [];
        int position = 0;
        while (position < treeContent.Length)
        {
            int nul = Array.IndexOf(treeContent, (byte)0, position);
            int space = nul < 0 ? -1 : Array.IndexOf(treeContent, (byte)' ', position, nul - position);
            if (space < 0 || nul + 1 + IdLength > treeContent.Length)
            {
                throw new InvalidDataException("Tree entry is cut short.");
            }

            entries.Add(new GitTreeEntry(
                ReadMode(treeContent.AsSpan(position, space - position)),
                Encoding.UTF8.GetString(treeContent, space + 1, nul - space - 1),
                Convert.ToHexStringLower(treeContent, nul + 1, IdLength)));
            position = nul + 1 + IdLength;
        }

        return entries;
    }

    private static int ReadMode(ReadOnlySpan<byte> octal)
    {
        if (octal.Length is 0 or > MaximumModeLength || octal.IndexOfAnyExceptInRange((byte)'0', (byte)'7') >= 0)
        {
            throw new InvalidDataException("Tree entry has no mode.");
        }

        int mode = 0;
        foreach (byte digit in octal)
        {
            mode = (mode * 8) + digit - '0';
        }

        return mode;
    }
}
