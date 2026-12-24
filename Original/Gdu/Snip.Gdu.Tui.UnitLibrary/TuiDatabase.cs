using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui;

/// <summary>The database the terminal UI's scans are kept in (<c>--db</c>).</summary>
/// <param name="StoreChanges">
/// Stores the tree with the top it is given again, because items of it were deleted or emptied; tells why it could not. A tree the
/// database does not hold is left out of it.
/// </param>
/// <param name="Disk">The disk the scans read, to see whether an item is still what was stored.</param>
public sealed record TuiDatabase(Func<DiskItem, string?> StoreChanges, IScanFileSystem Disk);
