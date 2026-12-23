namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>What a FROM clause can name in the catalogue. Tables and views share one set of names in each schema.</summary>
/// <param name="schema">The schema it is in: <c>main</c> or <c>temp</c>.</param>
/// <param name="name">Its name as created.</param>
/// <param name="sql">Its CREATE text as <c>sqlite_schema</c> keeps it (<c>schematab.html</c>).</param>
internal abstract class SqlTableOrView(string schema, string name, string sql)
{
    /// <summary>The schema it is in: <c>main</c> or <c>temp</c>.</summary>
    internal string Schema { get; } = schema;

    /// <summary>Its name as created.</summary>
    internal string Name { get; } = name;

    /// <summary>Its CREATE text as <c>sqlite_schema</c> keeps it (<c>schematab.html</c>).</summary>
    internal string Sql { get; } = sql;

    /// <summary>The triggers on it, in the order they were made. <see cref="SqlCatalogue"/> adds and removes them.</summary>
    internal List<SqlTrigger> Triggers { get; } = [];

    /// <summary><c>table</c> or <c>view</c>, as SQLite's messages say it.</summary>
    internal abstract string Kind { get; }
}
