using System.IO.Compression;
using System.Text;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

/// <summary>A repository written by hand into a temporary directory that is deleted on dispose.</summary>
internal sealed class TemporaryGitRepository : IDisposable
{
    public TemporaryGitRepository()
    {
        Root = Path.Combine(Path.GetTempPath(), "snip-eza-git-" + Guid.NewGuid().ToString("N"));
        GitDirectory = Path.Combine(Root, ".git");
        ObjectsDirectory = Path.Combine(GitDirectory, "objects");
        Directory.CreateDirectory(ObjectsDirectory);
    }

    public string Root { get; }

    public string GitDirectory { get; }

    public string ObjectsDirectory { get; }

    public GitRepositoryLocation Location => new(Root, GitDirectory, GitDirectory);

    public static byte[] Compress(byte[] data)
    {
        using MemoryStream compressed = new();
        using (ZLibStream zlib = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(data);
        }

        return compressed.ToArray();
    }

    public static byte[] TreeEntry(string mode, string name, string id) =>
        [.. Encoding.UTF8.GetBytes($"{mode} {name}\0"), .. Convert.FromHexString(id)];

    public void WriteFile(string relativePath, string text)
    {
        string path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    public void WriteGitFile(string relativePath, string text) => WriteFile(Path.Combine(".git", relativePath), text);

    public string WriteLoose(GitObjectType type, byte[] content)
    {
        string id = GitObjectHasher.Hash(type, content);
        byte[] raw = [.. Encoding.ASCII.GetBytes($"{GitObjectTypeNames.ToName(type)} {content.Length}\0"), .. content];
        WriteLooseRaw(id, raw);
        return id;
    }

    public void WriteLooseRaw(string id, byte[] raw)
    {
        string directory = Path.Combine(ObjectsDirectory, id[..2]);
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(Path.Combine(directory, id[2..]), Compress(raw));
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
