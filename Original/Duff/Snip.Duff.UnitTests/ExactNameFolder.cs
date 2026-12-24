namespace Snip.Duff;

/// <summary>A temporary folder on Windows whose files keep names that Windows would change, such as <c>a.</c>; every path to it is exact.</summary>
internal sealed class ExactNameFolder : IDisposable
{
    private const string ExactPrefix = @"\\?\";

    /// <summary>Gets the folder's full path, without the prefix.</summary>
    public string FullName { get; } = Directory.CreateTempSubdirectory("snip-duff-names-").FullName;

    /// <summary>Gets the folder's full path behind <c>\\?\</c>.</summary>
    public string ExactName => ExactPrefix + FullName;

    /// <summary>Creates a file, and its parent folder, of exactly this name.</summary>
    public ExactNameFolder Add(string name, string text)
    {
        string path = $@"{ExactName}\{name}";
        Directory.CreateDirectory(path[..path.LastIndexOf('\\')]);
        File.WriteAllText(path, text);
        return this;
    }

    public void Dispose()
    {
        // Without the prefix, deleting "a." would delete "a" and leave "a." behind.
        Directory.Delete(ExactName, recursive: true);
        Assert.IsFalse(Directory.Exists(ExactName));
    }
}
