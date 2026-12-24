using System.Security.Cryptography;
using System.Text;

namespace Snip.Eza.Git.Objects;

/// <summary>Computes an object's id as git does: the SHA-1 of "&lt;type&gt; &lt;size&gt;\0" followed by the content.</summary>
public static class GitObjectHasher
{
    /// <summary>Returns the id git gives an object of the given type and content, as 40 lowercase hex digits.</summary>
    /// <param name="type">The object type.</param>
    /// <param name="content">The object's content.</param>
    /// <returns>The object id.</returns>
    public static string Hash(GitObjectType type, ReadOnlySpan<byte> content)
    {
        byte[] header = Encoding.ASCII.GetBytes($"{GitObjectTypeNames.ToName(type)} {content.Length}\0");
        using IncrementalHash sha1 = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
        sha1.AppendData(header);
        sha1.AppendData(content);
        return Convert.ToHexStringLower(sha1.GetHashAndReset());
    }

    /// <summary>Returns the id git gives a blob holding these bytes.</summary>
    /// <param name="content">The blob's bytes.</param>
    /// <returns>The blob id.</returns>
    public static string HashBlob(ReadOnlySpan<byte> content) => Hash(GitObjectType.Blob, content);

    /// <summary>Returns the id git gives a blob holding a file's bytes exactly as they are on disk.</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The blob id.</returns>
    public static string HashFile(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        using FileStream file = File.OpenRead(path);
        using IncrementalHash sha1 = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
        sha1.AppendData(Encoding.ASCII.GetBytes($"{GitObjectTypeNames.ToName(GitObjectType.Blob)} {file.Length}\0"));
        byte[] buffer = new byte[1 << 16];
        for (int count = file.Read(buffer); count > 0; count = file.Read(buffer))
        {
            sha1.AppendData(buffer, 0, count);
        }

        return Convert.ToHexStringLower(sha1.GetHashAndReset());
    }
}
