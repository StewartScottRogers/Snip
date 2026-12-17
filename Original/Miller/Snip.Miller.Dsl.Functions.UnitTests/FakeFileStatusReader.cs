namespace Snip.Miller.Dsl.Functions;

/// <summary>A file-status reader that knows one file, <c>known.txt</c>.</summary>
internal sealed class FakeFileStatusReader : IMillerFileStatusReader
{
    public static MillerFileStatus Known { get; } = new("known.txt", 12, 420, 1715207874, false);

    public MillerFileStatus? ReadStatus(string path) => path == "known.txt" ? Known : null;
}
