using System.Diagnostics.CodeAnalysis;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>Chooses the disk of the machine this runs on.</summary>
internal static class ViewedFiles
{
    /// <summary>The disk of this machine.</summary>
    [ExcludeFromCodeCoverage(Justification = "Only one of the two can be reached on any machine.")]
    public static IViewedFiles ForThisMachine() => OperatingSystem.IsWindows() ? new WindowsViewedFiles() : new UnixViewedFiles();
}
