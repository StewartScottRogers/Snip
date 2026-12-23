namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A trigger as <see cref="SqlCatalogue"/> lists it. It has no rows and no root page.</summary>
public sealed class SqlSchemaTrigger : SqlSchemaObject
{
    /// <summary>Lists a trigger.</summary>
    internal SqlSchemaTrigger(SqlTrigger trigger)
        : base(trigger.Name, trigger.TableName, trigger.Sql)
    {
    }

    /// <inheritdoc/>
    public override string Type => "trigger";
}
