using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// The upsert clauses of an INSERT (sqlite.org <c>lang_upsert.html</c>): any number of
/// <c>ON CONFLICT [(indexed-column, ...) [WHERE expr]] DO NOTHING | DO UPDATE SET ... [WHERE expr]</c>. Only the last
/// may leave out its target (observed: an ON after a clause without one is a syntax error at it).
/// </summary>
internal static class SqlUpsertParser
{
    /// <summary>Parses the upsert clauses at the cursor, if any.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The clauses, in order, or empty.</returns>
    internal static SqlList<SqlUpsertClause> Parse(SqlStatementParser parser)
    {
        List<SqlUpsertClause> clauses = [];
        while (parser.Cursor.TryTakeKeyword("ON"))
        {
            SqlUpsertClause clause = ParseClause(parser);
            clauses.Add(clause);
            if (clause.Target.Count == 0)
            {
                break;
            }
        }

        return new SqlList<SqlUpsertClause>(clauses);
    }

    private static SqlUpsertClause ParseClause(SqlStatementParser parser)
    {
        parser.Cursor.ExpectKeyword("CONFLICT");
        SqlList<SqlIndexedColumn> target = [];
        SqlExpression? targetWhere = null;
        if (parser.Cursor.IsSymbol("("))
        {
            target = SqlStatementTerms.ParseIndexedColumns(parser);
            targetWhere = SqlStatementTerms.ParseWhere(parser);
        }

        parser.Cursor.ExpectKeyword("DO");
        if (parser.Cursor.TryTakeKeyword("NOTHING"))
        {
            return new SqlUpsertClause(target, targetWhere, null, null);
        }

        parser.Cursor.ExpectKeyword("UPDATE");
        parser.Cursor.ExpectKeyword("SET");
        SqlList<SqlAssignment> updates = SqlAssignmentListParser.Parse(parser);
        return new SqlUpsertClause(target, targetWhere, updates, SqlStatementTerms.ParseWhere(parser));
    }
}
