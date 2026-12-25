using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Select;
using Snip.Csvkit.Sql.Parsing.Statements;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A trigger in the catalogue (<c>lang_createtrigger.html</c>), which <see cref="SqlRowTriggers"/> runs.</summary>
/// <param name="Schema">The schema it is in.</param>
/// <param name="Name">Its name as created.</param>
/// <param name="On">The table or view it is on, whose <see cref="SqlTableOrView.Triggers"/> lists it.</param>
/// <param name="TableName">The name of <paramref name="On"/> as <c>sqlite_schema</c> has it in the trigger's row, whose letter case may differ.</param>
/// <param name="Sql">Its CREATE TRIGGER text as <c>sqlite_schema</c> keeps it, which a database file may have brought.</param>
internal sealed record SqlTrigger(string Schema, string Name, SqlTableOrView On, string TableName, string Sql)
{
    private readonly Lazy<SqlCreateTriggerStatement?> definition = new(() => Parse(Sql, On), false);

    /// <summary>
    /// What it does, parsed when first asked for; null when Snip cannot run it, as its text does not parse, is outside the SQL
    /// Snip knows or is no trigger that its table or view may have. No write may then pass it over (ADR-0429).
    /// </summary>
    internal SqlCreateTriggerStatement? Definition => definition.Value;

    private static SqlCreateTriggerStatement? Parse(string sql, SqlTableOrView on)
    {
        try
        {
            SqlList<SqlStatement> statements = SqlStatementParser.Parse(sql, new SqlSelectParser());
            return statements is [SqlCreateTriggerStatement trigger] && (trigger.Time == SqlTriggerTime.InsteadOf) == on is SqlView ? trigger : null;
        }
        catch (SqlException)
        {
            return null;
        }
    }
}
