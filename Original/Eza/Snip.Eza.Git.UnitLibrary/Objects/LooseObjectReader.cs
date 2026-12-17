using System.IO.Compression;
using System.Text;

namespace Snip.Eza.Git.Objects;

/// <summary>Reads a loose object: objects/&lt;2 hex&gt;/&lt;38 hex&gt;, zlib-compressed, "&lt;type&gt; &lt;size&gt;\0" then the content.</summary>
internal static class LooseObjectReader
{
    /// <summary>Reads the loose object with the given id, or <see langword="null"/> when there is no such file.</summary>
    public static GitObject? Read(string objectsDirectory, string id)
    {
        string path = Path.Combine(objectsDirectory, id[..2], id[2..]);
        if (!File.Exists(path))
        {
            return null;
        }

        using FileStream file = File.OpenRead(path);
        using ZLibStream zlib = new(file, CompressionMode.Decompress);
        using MemoryStream inflated = new();
        zlib.CopyTo(inflated);
        return Parse(inflated.ToArray());
    }

    /// <summary>Splits an inflated loose object into its type and content.</summary>
    public static GitObject Parse(byte[] raw)
    {
        int nul = Array.IndexOf(raw, (byte)0);
        int space = nul < 0 ? -1 : Array.IndexOf(raw, (byte)' ', 0, nul);
        if (space < 0)
        {
            throw new InvalidDataException("Loose object has no '<type> <size>' header.");
        }

        GitObjectType type = GitObjectTypeNames.FromName(Encoding.ASCII.GetString(raw, 0, space));
        return new GitObject(type, raw[(nul + 1)..]);
    }
}
