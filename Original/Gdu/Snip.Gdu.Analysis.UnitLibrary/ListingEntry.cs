using Snip.Gdu.Scanner;

namespace Snip.Gdu.Analysis;

/// <summary>One line of a gdu listing before it is formatted.</summary>
/// <param name="Item">The item the line is about.</param>
/// <param name="DisplayPath">The name or path gdu prints for it, without the <c>/</c> gdu puts before a listed directory's name.</param>
/// <param name="Depth">How many levels below the listed root it is: 0 for the root itself.</param>
public sealed record ListingEntry(DiskItem Item, string DisplayPath, int Depth);
