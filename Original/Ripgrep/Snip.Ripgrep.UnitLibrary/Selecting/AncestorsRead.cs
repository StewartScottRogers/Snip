namespace Snip.Ripgrep.Selecting;

/// <summary>
/// Remembers which ignore files above the search roots rg still holds, which it then does not read or report again. On
/// one thread it holds those above the last path that is a directory; on several it can hold those of every path.
/// </summary>
/// <param name="isSerial">Whether the walk goes through one path at a time.</param>
internal sealed class AncestorsRead(bool isSerial)
{
    private readonly Lock entering = new();
    private HashSet<string> held = new(StringComparer.Ordinal);

    /// <summary>Comes to a path that is a directory, and returns the files that are not read again.</summary>
    /// <param name="files">The files read for the directories above it, whose paths are real ones, so that each file has one.</param>
    public IReadOnlySet<string> Enter(IEnumerable<string> files)
    {
        HashSet<string> above = new(files, StringComparer.Ordinal);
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
