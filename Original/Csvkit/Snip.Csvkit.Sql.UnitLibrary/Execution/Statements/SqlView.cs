using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A view in the catalogue (<c>lang_createview.html</c>): a SELECT that runs when a statement reads the view.</summary>
/// <param name="schema">The schema the view is in: <c>main</c> or <c>temp</c>.</param>
/// <param name="create">The CREATE VIEW statement.</param>
internal sealed class SqlView(string schema, SqlCreateViewStatement create)
    : SqlTableOrView(schema, create.View.Name, "CREATE VIEW " + create.Definition)
{
    /// <inheritdoc/>
    internal override string Kind => "view";

    /// <summary>The names CREATE VIEW gave its columns, or empty.</summary>
    internal IReadOnlyList<string> Columns { get; } = create.Columns;

    /// <summary>The SELECT it stands for.</summary>
    internal SqlSelectStatement Select { get; } = create.Select;

    /// <summary>What the SELECT reads and how deeply it nests.</summary>
    internal SqlSelectReferences References { get; } = create.References;
}
