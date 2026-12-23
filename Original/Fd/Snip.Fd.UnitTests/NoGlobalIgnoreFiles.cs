using Snip.Ignore;

namespace Snip.Fd;

/// <summary>Stands in for the global ignore files of a user who has none, so that no test reads those of the user who runs it.</summary>
internal static class NoGlobalIgnoreFiles
{
    public static FdGlobalIgnoreFiles Create() => new(new NoFiles(), _ => null, _ => string.Empty, _ => false, OperatingSystem.IsWindows());

    private sealed class NoFiles : IIgnoreFileSystem
    {
        public bool Exists(string path) => false;

        public byte[]? ReadFile(string path) => null;
    }
}
