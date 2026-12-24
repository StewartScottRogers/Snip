using System.Diagnostics.CodeAnalysis;
using System.Text;
using Snip.Fd.Output;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>A walked entry as the result colours see it. It reads the disk only for what the colours ask, and its status once.</summary>
/// <param name="entry">The entry; a followed link is given as its target, under its own name.</param>
/// <param name="statusReader">Reads what a file or directory is.</param>
/// <param name="fileSystem">Tells whether a link leads anywhere.</param>
internal sealed class FdWalkedEntryForColour(WalkEntry entry, IFdFileStatusReader statusReader, IWalkFileSystem fileSystem) : IFdColouredEntry
{
    private readonly Lazy<FdFileStatus?> status = new(() => statusReader.Read(entry.FullPath), LazyThreadSafetyMode.None);

    /// <summary>The status reader for the platform Snip runs on.</summary>
    public static IFdFileStatusReader StatusReaderForCurrentPlatform { get; } = SelectStatusReader();

    /// <inheritdoc/>
    /// <remarks>
    /// .NET shows a name that is not valid UTF-8 with U+FFFD in it, and finds no file by that name; on Windows such a
    /// name holds half of a surrogate pair.
    /// </remarks>
    public string? Name =>
        (status.Value is null && entry.Name.Contains('\uFFFD', StringComparison.Ordinal)) || !IsWellFormed(entry.Name) ? null : entry.Name;

    /// <inheritdoc/>
    public FdFileKind Kind =>
        entry.IsDirectory ? FdFileKind.Directory
        : entry.IsLink ? FdFileKind.Link
        : status.Value?.Kind ?? FdFileKind.File;

    /// <inheritdoc/>
    public int Mode => status.Value?.Mode ?? 0;

    /// <inheritdoc/>
    public long HardLinkCount => statusReader.ReadHardLinkCount(entry.FullPath);

    /// <inheritdoc/>
    public bool LinkLeadsSomewhere
    {
        get
        {
            try
            {
                _ = fileSystem.Follow(entry.FullPath);
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }

    private static bool IsWellFormed(string text)
    {
        for (int index = 0; index < text.Length; index++)
        {
            if (char.IsSurrogate(text[index]))
            {
                if (!Rune.TryGetRuneAt(text, index, out _))
                {
                    return false;
                }

                index++;
            }
        }

        return true;
    }

    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static IFdFileStatusReader SelectStatusReader() =>
        OperatingSystem.IsWindows() ? new WindowsFdFileStatusReader() : new UnixFdFileStatusReader();
}
