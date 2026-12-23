namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// One row of a schema's <c>sqlite_schema</c> table (<c>schematab.html</c>): a table, index, view or trigger of the database. What it
/// lists is read when asked for, so it shows the database as it is then.
/// </summary>
public abstract class SqlSchemaObject
{
    /// <summary>Only the kinds here derive from it.</summary>
    private protected SqlSchemaObject(string name, string tableName, string? sql)
    {
        Name = name;
        TableName = tableName;
        Sql = sql;
    }

    /// <summary>The <c>type</c> column: <c>table</c>, <c>index</c>, <c>view</c> or <c>trigger</c>.</summary>
    public abstract string Type { get; }

    /// <summary>The <c>name</c> column: the object's name as created.</summary>
    public string Name { get; }

    /// <summary>The <c>tbl_name</c> column: the table's own name, or the name of the table an index or trigger is on.</summary>
    public string TableName { get; }

    /// <summary>
    /// The <c>sql</c> column: the CREATE text as SQLite keeps it, or null for the index of a UNIQUE or PRIMARY KEY
    /// constraint (<c>sqlite_autoindex_*</c>, <c>fileformat2.html</c> 2.6.2).
    /// </summary>
    public string? Sql { get; }

    /// <summary>Its rowid in <c>sqlite_schema</c>: one more than the largest there when it was created.</summary>
    internal long RowId { get; set; }
}
