namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>A b-tree cell, or the part of one that an interior cell holds after its child's number (<c>fileformat2.html</c> 1.6).</summary>
/// <param name="Bytes">The bytes as the page holds them.</param>
/// <param name="OverflowPage">The first page of the chain with the rest of its payload; 0 when the cell holds all of it.</param>
internal readonly record struct SqliteCell(byte[] Bytes, uint OverflowPage = 0);
