using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// One column of a CREATE TABLE: <c>name [type-name] [column-constraint ...]</c> (sqlite.org
/// <c>syntax/column-def.html</c>). The type name takes every name after the column's own, <c>GENERATED</c> and
/// <c>ALWAYS</c> included, so <c>a INT GENERATED ALWAYS AS (1)</c> declares the type <c>INT GENERATED ALWAYS</c> and
/// then the constraint <c>AS (1)</c>; <see cref="SqlDeclaredType"/> gives the type SQLite keeps (observed).
/// </summary>
internal static class SqlColumnDefinitionParser
{
    private static readonly HashSet<string> NoEndingKeywords = [];

    /// <summary>Parses the column definition at the cursor.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The column.</returns>
    internal static SqlColumnDefinition Parse(SqlStatementParser parser)
    {
        string name = SqlStatementTerms.TakeName(parser.Cursor);
        string typeName = parser.Expressions.ParseTypeName(NoEndingKeywords);
        return new SqlColumnDefinition(name, typeName, ParseConstraints(parser, name));
    }

    /// <summary>
    /// The column's constraints. A <c>CONSTRAINT name</c> names every constraint after it in the column, and may name
    /// none (observed: <c>a CONSTRAINT c CHECK (a&gt;0) CHECK (a&lt;10)</c> reports the second failure as <c>c</c>;
    /// <c>a CONSTRAINT c</c> parses).
    /// </summary>
    private static SqlList<SqlColumnConstraint> ParseConstraints(SqlStatementParser parser, string column)
    {
        List<SqlColumnConstraint> constraints = [];
        string? name = null;
        while (true)
        {
            if (parser.Cursor.TryTakeKeyword("CONSTRAINT"))
            {
                name = SqlStatementTerms.TakeName(parser.Cursor);
            }
            else if (SqlColumnConstraintParser.TryParse(parser, column, name, out SqlColumnConstraint? constraint))
            {
                AddUnlessDropped(constraints, constraint);
            }
            else
            {
                return new SqlList<SqlColumnConstraint>(constraints);
            }
        }
    }

    private static void AddUnlessDropped(List<SqlColumnConstraint> constraints, SqlColumnConstraint? constraint)
    {
        if (constraint is not null)
        {
            constraints.Add(constraint);
        }
    }
}
