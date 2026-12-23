using System.Collections.Concurrent;
using Snip.Gdu.Scanner.Unix;

namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>
/// gdu's <c>extent.Meter</c>: asks only about regular files, so no pipe or device is ever opened, and only once of a file
/// system that cannot answer. A file macOS compressed keeps its usage, as APFS reports that it owns nothing.
/// </summary>
/// <param name="statuses">Reads what is at a path, without following a symbolic link.</param>
/// <param name="splits">Reads the two parts of a file's usage.</param>
internal sealed class SharedUsageMeter(IUnixFileStatusReader statuses, IUsageSplitReader splits) : ISharedUsageMeter
{
    private readonly ConcurrentDictionary<ulong, bool> _devicesThatCannot = new();

    /// <inheritdoc/>
    public UsageSplit? Measure(string path, long diskUsage)
    {
        if (statuses.ReadWithoutFollowing(path) is not { IsRegularFile: true, IsCompressed: false } status || _devicesThatCannot.ContainsKey(status.Device))
        {
            return null;
        }

        UsageSplit? split = splits.Read(path, diskUsage, out bool fileSystemCannot);
        if (fileSystemCannot)
        {
            _devicesThatCannot[status.Device] = true;
        }

        return split;
    }
}
