using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Everything a SELECT runs against: the tables, the functions, the bound parameters, the statement's time, and the
/// stages that later tasks plug in for the clauses this executor does not run itself.
/// </summary>
/// <param name="Tables">The tables FROM clauses name.</param>
/// <param name="Functions">The functions calls reach, usually <see cref="SqlFunctionRegistry.BuiltIn"/>.</param>
/// <param name="StatementTime">The time the statement started, which <c>CURRENT_TIMESTAMP</c> and its kin show.</param>
public sealed record SqlSelectEnvironment(ITableSource Tables, SqlFunctionRegistry Functions, DateTimeOffset StatementTime)
{
    /// <summary>The bound parameters by name as written (<c>?1</c>, <c>:name</c>); one not here is NULL.</summary>
    public IReadOnlyDictionary<string, SqlValue> Parameters { get; init; } = new Dictionary<string, SqlValue>();

    /// <summary>
    /// The schema whose tables unqualified names stand for, which <c>no such table: main.t</c> then shows (observed, in a view
    /// of <c>main</c>); null where a name is looked up in every schema.
    /// </summary>
    public string? UnqualifiedSchema { get; init; }

    /// <summary>Groups rows for GROUP BY, HAVING and aggregate functions, or null when none is plugged in.</summary>
    public ISqlGroupingStage? Grouping { get; init; }

    /// <summary>Runs <c>UNION</c>, <c>INTERSECT</c> and <c>EXCEPT</c>, or null when none is plugged in.</summary>
    public ISqlCompoundRunner? Compounds { get; init; }

    /// <summary>Binds a WITH clause's common table expressions, or null when none is plugged in.</summary>
    public ISqlCommonTableBinder? CommonTables { get; init; }

    /// <summary>
    /// Whether a SELECT is run only to find the errors SQLite raises as it compiles one: every core then has one row of NULLs in
    /// place of its tables' rows, which no condition leaves out, so that the names in its subqueries are looked up too.
    /// </summary>
    internal bool ChecksNamesOnly { get; init; }

    /// <summary>What keeps the results of subqueries that read nothing outside themselves, or null when each runs every time.</summary>
    internal SqlKeptSubqueries? Subqueries { get; init; }

    /// <summary>What looks up the names in SELECTs, which are then planned and not run; else null.</summary>
    internal SqlCorrelationCheck? Correlation { get; init; }

    /// <summary>What notes the tables read; with none that can change, everything that is kept stays current.</summary>
    internal SqlTableReads Reads { get; init; } = new(_ => null, () => 0);
}
