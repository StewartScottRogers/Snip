namespace Snip.Eza.Listing;

/// <summary>A folder in the current directory, for tests that need a relative path; it is deleted on dispose.</summary>
internal sealed class FolderHere : IDisposable
{
    public FolderHere() => Directory.CreateDirectory(FullPath);

    public string Name { get; } = "snip-eza-here-" + Guid.NewGuid().ToString("N");

    public string FullPath => Path.Join(Environment.CurrentDirectory, Name);

    public void Dispose() => Directory.Delete(FullPath, recursive: true);
}
