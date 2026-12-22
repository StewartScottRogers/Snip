namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A view as <see cref="SqlCatalogue"/> lists it. It has no rows and no root page of its own.</summary>
public sealed class SqlSchemaView : SqlSchemaObject
{
    /// <summary>Lists a view.</summary>
    internal SqlSchemaView(SqlView view)
        : base(view.Name, view.Name, view.Sql)
    {
    }

    /// <inheritdoc/>
    public override string Type => "view";
}
