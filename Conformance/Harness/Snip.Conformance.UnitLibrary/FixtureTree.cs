namespace Snip.Conformance;

/// <summary>A fixture tree on disk, written by <see cref="FixtureTreeBuilder.WriteTo" />; disposing it deletes it.</summary>
public sealed class FixtureTree : IDisposable
{
    internal FixtureTree(string rootPath) => RootPath = rootPath;

    /// <summary>Gets the absolute path of the tree's root directory.</summary>
    public string RootPath { get; }

    /// <summary>Deletes the tree and everything a program added to it.</summary>
    public void Dispose()
    {
        if (Directory.Exists(RootPath))
        {
            Directory.Delete(RootPath, recursive: true);
        }
    }
}
