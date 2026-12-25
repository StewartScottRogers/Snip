using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Fd.Filters;
using Snip.Fd.Output;
using Snip.UnixPaths;

namespace Snip.Fd;

/// <summary>
/// Reads an entry's type on Linux and macOS from its status, and asks the system itself whether the user may execute it, by the
/// effective user and groups (ADR-0445).
/// </summary>
// Not measured: coverage is measured on Windows only, where this cannot run. FdTypeFilterTests run it elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal sealed class UnixFdEntryTypeReader : IFdEntryTypeReader
{
    private const int MayExecute = 1;
    private const int LinuxCurrentDirectory = -100;
    private const int LinuxEffectiveUser = 0x200;
    private const int MacCurrentDirectory = -2;
    private const int MacEffectiveUser = 0x10;
    private const int FileTypeShift = 12;

    private readonly UnixFdFileStatusReader statusReader = new();
    private readonly ConcurrentDictionary<string, Lazy<Dictionary<string, EntryKind>>> specialFilesByFolder = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public IFdEntryTypeReader ForOneSearch() => new UnixFdEntryTypeReader();

    /// <inheritdoc/>
    /// <remarks>
    /// A folder that may be listed but not searched gives no status of its entries, only their types, which are all fd reads anywhere.
    /// </remarks>
    public EntryKind ReadKind(string path) => statusReader.Read(path) is FdFileStatus status ? KindOf(status.Kind) : KindInFolder(path);

    /// <inheritdoc/>
    public bool IsExecutable(string path, bool mayLeadToDirectory)
    {
        (int directory, int flags) = OperatingSystem.IsMacOS() ? (MacCurrentDirectory, MacEffectiveUser) : (LinuxCurrentDirectory, LinuxEffectiveUser);
        return CheckAccess(directory, path, MayExecute, flags) == 0;
    }

    private EntryKind KindInFolder(string path)
    {
        string folder = Path.GetDirectoryName(path) ?? path;
        return specialFilesByFolder.GetOrAdd(folder, static listed => new(() => ListSpecialFiles(listed))).Value.GetValueOrDefault(Path.GetFileName(path), EntryKind.File);
    }

    private static Dictionary<string, EntryKind> ListSpecialFiles(string folder)
    {
        Dictionary<string, EntryKind> kinds = new(StringComparer.Ordinal);
        try
        {
            foreach (UnixEntryName entry in UnixFiles.NamesIn(folder))
            {
                // No type is told as 0; then, as for a regular file, the name is left out.
                if (entry.Type != 0 && KindOf(UnixFdFileStatusReader.KindOf(entry.Type << FileTypeShift)) is var kind and not EntryKind.File)
                {
                    kinds.TryAdd(PathBytes.ReplacementTextOf(entry.Name), kind);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The folder was deleted, or closed to the user, since the walk listed it.
        }

        return kinds;
    }

    private static EntryKind KindOf(FdFileKind kind) => kind switch
    {
        FdFileKind.File => EntryKind.File,
        FdFileKind.Directory => EntryKind.Directory,
        FdFileKind.Link => EntryKind.Symlink,
        FdFileKind.Pipe => EntryKind.Pipe,
        FdFileKind.Socket => EntryKind.Socket,
        FdFileKind.BlockDevice => EntryKind.BlockDevice,
        FdFileKind.CharacterDevice => EntryKind.CharDevice,
        _ => EntryKind.Other,
    };

    [DllImport("libc", EntryPoint = "faccessat")]
    private static extern int CheckAccess(int directory, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode, int flags);
}
