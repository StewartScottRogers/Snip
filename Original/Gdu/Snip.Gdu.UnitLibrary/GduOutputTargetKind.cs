namespace Snip.Gdu;

/// <summary>What is at the path of <c>--output-file</c>, any link followed, which decides how gdu writes to it.</summary>
internal enum GduOutputTargetKind
{
    /// <summary>Nothing, or a link that leads nowhere: the export takes its place.</summary>
    Nothing,

    /// <summary>A regular file: the export replaces it once it is whole.</summary>
    RegularFile,

    /// <summary>A named pipe, a socket, a device, or a file no path leads to: written to as it is.</summary>
    WrittenInPlace,

    /// <summary>A directory, which is refused once there is something to write.</summary>
    Directory,
}
