namespace Snip.Ripgrep.Selecting;

/// <summary>
/// Remembers above which search roots rg still holds the ignore files, which it then does not read or report again. On
/// one thread it holds those above the last path that is a directory; on several it can hold those of every path.
/// </summary>
/// <param name="isSerial">Whether the walk goes through one path at a time.</param>
internal sealed class AncestorsRead(bool isSerial)
{
    private readonly Lock entering = new();
    private HashSet<string> held = new(StringComparer.Ordinal);

    /// <summary>Comes to a path that is a directory, and returns the directories whose files, and the files that, are not read again.</summary>
    /// <param name="fullPath">The directory's full path.</param>
    /// <param name="files">Files read for the directories above it that do not lie in one of them.</param>
    public IReadOnlySet<string> Enter(string fullPath, IEnumerable<string> files)
    {
        HashSet<string> above = new(files, StringComparer.Ordinal);
        for (string? directory = Path.GetDirectoryName(fullPath); directory is not null; directory = Path.GetDirectoryName(directory))
        {
            above.Add(Path.TrimEndingDirectorySeparator(directory));
        }

        lock (entering)
        {
            HashSet<string> before = held;
            held = isSerial ? above : [.. before, .. above];
            return before;
        }
    }

    /// <summary>Comes to a path that is not a directory.</summary>
    public void Leave()
    {
        if (isSerial)
        {
            held = [];
        }
    }
}
