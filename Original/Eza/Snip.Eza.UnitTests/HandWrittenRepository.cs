using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Snip.Eza.Git.Objects;

namespace Snip.Eza;

/// <summary>Writes a git repository by hand - <c>HEAD</c>, loose objects and an index - so the tests need no git.</summary>
internal static class HandWrittenRepository
{
    /// <summary>Makes <paramref name="top"/> the top of a repository. The files on disk are left to the caller.</summary>
    /// <param name="top">The working tree's directory.</param>
    /// <param name="branch">The branch <c>HEAD</c> names, or <see langword="null"/> for a detached <c>HEAD</c>.</param>
    /// <param name="files">Each path, its content in the commit and its content in the index; <see langword="null"/> where it is absent. None leaves the branch unborn.</param>
    public static void Create(string top, string? branch, params (string Path, string? Committed, string? Staged)[] files)
    {
        string git = Path.Join(top, ".git");
        Directory.CreateDirectory(Path.Join(git, "objects"));
        Directory.CreateDirectory(Path.Join(git, "refs", "heads"));
        File.WriteAllText(Path.Join(git, "HEAD"), $"ref: refs/heads/{branch}\n");
        if (files.Length == 0)
        {
            return;
        }

        string tree = WriteTree(git, [.. files.Where(file => file.Committed is not null).Select(file => (file.Path, file.Committed!))]);
        string commit = WriteObject(git, GitObjectType.Commit, Encoding.ASCII.GetBytes($"tree {tree}\n\nmessage\n"));
        File.WriteAllText(branch is null ? Path.Join(git, "HEAD") : Path.Join(git, "refs", "heads", branch), commit + "\n");
        File.WriteAllBytes(Path.Join(git, "index"), Index([.. files.Where(file => file.Staged is not null).Select(file => (file.Path, file.Staged!))]));
    }

    private static string WriteTree(string git, (string Path, string Content)[] files)
    {
        List<byte> tree = [];
        foreach (IGrouping<string, (string Path, string Content)> group in files.GroupBy(file => file.Path.Split('/')[0]))
        {
            bool isDirectory = group.First().Path.Contains('/', StringComparison.Ordinal);
            string id = isDirectory
                ? WriteTree(git, [.. group.Select(file => (file.Path[(group.Key.Length + 1)..], file.Content))])
                : WriteObject(git, GitObjectType.Blob, Encoding.UTF8.GetBytes(group.First().Content));
            tree.AddRange([.. Encoding.UTF8.GetBytes($"{(isDirectory ? "40000" : "100644")} {group.Key}\0"), .. Convert.FromHexString(id)]);
        }

        return WriteObject(git, GitObjectType.Tree, [.. tree]);
    }

    private static string WriteObject(string git, GitObjectType type, byte[] content)
    {
        byte[] stored = [.. Encoding.ASCII.GetBytes($"{GitObjectTypeNames.ToName(type)} {content.Length}\0"), .. content];
        string id = GitObjectHasher.Hash(type, content);
        string directory = Path.Join(git, "objects", id[..2]);
        Directory.CreateDirectory(directory);
        using ZLibStream file = new(File.Create(Path.Join(directory, id[2..])), CompressionLevel.Fastest);
        file.Write(stored);
        return id;
    }

    // Each entry's recorded time is zero, so the reader compares contents.
    private static byte[] Index((string Path, string Content)[] files)
    {
        byte[] header = new byte[12];
        "DIRC"u8.CopyTo(header);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4), 2);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(8), (uint)files.Length);
        return [.. header, .. files.SelectMany(file => IndexEntry(file.Path, Encoding.UTF8.GetBytes(file.Content))), .. new byte[20]];
    }

    private static byte[] IndexEntry(string path, byte[] content)
    {
        byte[] name = Encoding.UTF8.GetBytes(path);
        byte[] entry = new byte[(62 + name.Length + 8) & ~7];
        BinaryPrimitives.WriteUInt32BigEndian(entry.AsSpan(24), Convert.ToUInt32("100644", 8));
        BinaryPrimitives.WriteUInt32BigEndian(entry.AsSpan(36), (uint)content.Length);
        Convert.FromHexString(GitObjectHasher.HashBlob(content)).CopyTo(entry, 40);
        BinaryPrimitives.WriteUInt16BigEndian(entry.AsSpan(60), (ushort)name.Length);
        name.CopyTo(entry, 62);
        return entry;
    }
}
