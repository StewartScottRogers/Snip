namespace Snip.Miller;

/// <summary>A temporary folder for time-zone databases, deleted when disposed.</summary>
internal sealed class ZoneFolder : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("snip-zone-databases-");

    /// <summary>Gets the folder.</summary>
    public string Root => this.root.FullName;

    /// <summary>Writes a file under the folder, its folders too.</summary>
    /// <param name="name">The file's name under the folder, with <c>/</c>.</param>
    /// <param name="bytes">What it holds.</param>
    /// <returns>Its path.</returns>
    public string Add(string name, byte[] bytes)
    {
        string path = Path.Combine([this.Root, .. name.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    public void Dispose() => this.root.Delete(recursive: true);
}
