namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>
/// A temporary directory with <c>in/file</c> (5 bytes), <c>in/sub/deep</c>, the links <c>in/filelink</c> and
/// <c>in/dirlink</c> to <c>out/precious</c> and <c>out</c>, and <c>out/precious</c>. Disposing it deletes it.
/// </summary>
internal sealed class TemporaryDeletionTree : IDisposable
{
    private readonly string top = Directory.CreateTempSubdirectory("snip-gdu-delete-").FullName;

    public TemporaryDeletionTree()
    {
        Directory.CreateDirectory(PathOf("in", "sub"));
        Directory.CreateDirectory(PathOf("out"));
        File.WriteAllText(PathOf("in", "file"), "bytes");
        File.WriteAllText(PathOf("in", "sub", "deep"), "deep");
        File.WriteAllText(Precious, "precious");
        File.CreateSymbolicLink(PathOf("in", "filelink"), Precious);
        Directory.CreateSymbolicLink(PathOf("in", "dirlink"), PathOf("out"));
    }

    public string Precious => PathOf("out", "precious");

    public string PathOf(params string[] names) => Path.Join([top, .. names]);

    public void Dispose() => Directory.Delete(top, recursive: true);
}
