namespace Snip.Gdu.Report.Json;

/// <summary>The directory an imported entry is read under: its path, as gdu's GetPath joins it, and the device its entries lie on.</summary>
/// <param name="Path">The directory's path.</param>
/// <param name="Device">The device, from the export's <c>dev</c> or inherited from the directory above; 0 at the top without one.</param>
internal sealed record ImportedParent(string Path, ulong Device);
