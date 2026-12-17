namespace Snip.Gdu.Scanner;

/// <summary>Gdu.md's fixture t on disk, with the modification times measured against gdu 6.0.0.</summary>
internal static class FixtureT
{
    private const long Old = 1588662000;
    private const long OneTxt = 1609581845;
    private const long TwoJson = 1641117845;

    public static string Create()
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-scan-").FullName;
        string t = Path.Join(directory, "t");
        Write(Path.Join(t, "a", "one.txt"), 1000, OneTxt);
        Write(Path.Join(t, "a", "b", "two.json"), 5000, TwoJson);
        Write(Path.Join(t, "c", "x.yaml"), 1, Old);
        Write(Path.Join(t, ".h", "h.txt"), 300, Old);
        foreach (string folder in new[] { Path.Join(t, "a", "b"), Path.Join(t, "a"), Path.Join(t, "c"), Path.Join(t, ".h"), t })
        {
            Directory.SetLastWriteTimeUtc(folder, DateTimeOffset.FromUnixTimeSeconds(Old).UtcDateTime);
        }

        return directory;
    }

    public static string Expected(string root, long directorySize) => string.Join(
        '\n',
        $" {root} asize={6301 + (5 * directorySize)} dsize={6301 + (5 * directorySize)} items=9 mtime={TwoJson}",
        $"  .h asize={300 + directorySize} dsize={300 + directorySize} items=2 mtime={Old}",
        $"   h.txt asize=300 dsize=300 items=1 mtime={Old}",
        $"  a asize={6000 + (2 * directorySize)} dsize={6000 + (2 * directorySize)} items=4 mtime={TwoJson}",
        $"   one.txt asize=1000 dsize=1000 items=1 mtime={OneTxt}",
        $"   b asize={5000 + directorySize} dsize={5000 + directorySize} items=2 mtime={TwoJson}",
        $"    two.json asize=5000 dsize=5000 items=1 mtime={TwoJson}",
        $"  c asize={1 + directorySize} dsize={1 + directorySize} items=2 mtime={Old}",
        $"   x.yaml asize=1 dsize=1 items=1 mtime={Old}");

    private static void Write(string path, int length, long modified)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[length]);
        File.SetLastWriteTimeUtc(path, DateTimeOffset.FromUnixTimeSeconds(modified).UtcDateTime);
    }
}
