using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>The tables and views as a view or trigger of a schema names them: a name without a schema is one of its own.</summary>
/// <param name="tables">The tables and views of every schema.</param>
/// <param name="schema">The schema.</param>
internal sealed class SqlTablesOfOneSchema(ITableSource tables, string schema) : ITableSource
{
    /// <inheritdoc/>
    public bool TryFindTable(SqlQualifiedName name, [NotNullWhen(true)] out SqlTableContents? table) =>
        tables.TryFindTable(name.Schema is null ? name with { Schema = schema } : name, out table);
}
