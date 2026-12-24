using Snip.Fd.Output;

namespace Snip.Fd;

/// <summary>Answers for Windows without reading anything: fd sees no permission bits, no special files and one hard link there.</summary>
internal sealed class WindowsFdFileStatusReader : IFdFileStatusReader
{
    /// <inheritdoc/>
    public FdFileStatus? Read(string path) => new FdFileStatus(FdFileKind.File, 0);

    /// <inheritdoc/>
    public long ReadHardLinkCount(string path) => 1;
}
