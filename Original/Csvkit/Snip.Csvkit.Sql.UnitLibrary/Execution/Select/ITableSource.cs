using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// The tables a SELECT reads, by name. The session's catalogue implements it; the SELECT executor only asks, so it
/// depends on no storage engine.
/// </summary>
public interface ITableSource
{
    /// <summary>Finds a table as a FROM clause names it, without regard to ASCII case.</summary>
    /// <param name="name">The name as written, with its schema when one was given (<c>main.t</c>).</param>
    /// <param name="table">The table's columns and rows, or <see langword="null"/>.</param>
    /// <returns>False when no table has that name; the executor then raises <c>no such table: name</c>.</returns>
    bool TryFindTable(SqlQualifiedName name, [NotNullWhen(true)] out SqlTableContents? table);
}
