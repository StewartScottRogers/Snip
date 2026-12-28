using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>What a deletion changed on the disk, for the tree to follow.</summary>
/// <param name="Changed">The items deleted or moved to the trash, or the one file truncated.</param>
/// <param name="Failure">Why it stopped, or <see langword="null"/> when all was done.</param>
internal sealed record DeletionOutcome(IReadOnlyList<DiskItem> Changed, string? Failure);
