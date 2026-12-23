using System.Diagnostics.CodeAnalysis;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>Chooses the disk to delete on.</summary>
internal static class DeletionFiles
{
    /// <summary>This machine's disk.</summary>
    [ExcludeFromCodeCoverage(Justification = "Only one of the two is made on any one system.")]
    public static IDeletionFiles ForThisMachine() => OperatingSystem.IsWindows() ? new WindowsDeletionFiles() : new UnixDeletionFiles();
}
