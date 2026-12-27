namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>A finished b-tree page that needs a parent.</summary>
/// <param name="Page">The page's number.</param>
/// <param name="Separator">
/// The key that parts it from the next page, as an interior cell holds it after the child's number (<c>fileformat2.html</c>
/// 1.6): a table's largest rowid on the page, or an index's next entry whole. The last page of a level has none, so its is
/// not read.
/// </param>
internal readonly record struct SqliteTreeNode(uint Page, SqliteCell Separator);
