using System.Text;
using Snip.Csvkit.Agatesql.Dialects;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Compiling;

/// <summary>
/// SQLAlchemy 2.1.10's <c>DDLCompiler</c> for <c>CreateTable</c> (<c>compiler.py</c> lines 7295-7863), for the tables
/// agate-sql builds: no primary key, foreign key, default, identity or computed column, and at most one unnamed
/// <c>UniqueConstraint</c>. A dialect whose DDL differs overrides a method, as SQLAlchemy's dialect DDL compilers
/// subclass this one.
/// </summary>
public class SqlDdlCompiler
{
    /// <summary>
    /// Ports <c>visit_create_table</c> (lines 7295-7345): <c>\nCREATE TABLE name (</c>, each column on its own line after a
    /// tab, the lines joined by <c>, \n</c>, the table constraints as one more line, then <c>\n)</c>, the dialect's
    /// table options and <c>\n\n</c>. A <c>CompileError</c> from a column names the table and column.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="dialect">The dialect whose preparer and type compiler are used.</param>
    /// <returns>The statement as SQLAlchemy's <c>str()</c> of the compiled <c>CreateTable</c> gives it.</returns>
    /// <exception cref="SqlCompileException">A name holds one of SQLAlchemy's placeholder tokens.</exception>
    public virtual string CreateTable(SqlTable table, SqlDialect dialect)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(dialect);
        StringBuilder text = new("\nCREATE TABLE ");
        text.Append(dialect.Preparer.FormatTable(table)).Append(' ');
        string suffix = CreateTableSuffix(table);
        if (suffix.Length > 0)
        {
            text.Append(suffix).Append(' ');
        }

        text.Append('(');
        string separator = "\n";
        foreach (SqlColumn column in table.Columns)
        {
            text.Append(separator).Append('\t').Append(CreateColumn(table, column, dialect));
            separator = ", \n";
        }

        string constraints = CreateTableConstraints(table, dialect);
        if (constraints.Length > 0)
        {
            text.Append(separator).Append('\t').Append(constraints);
        }

        return text.Append("\n)").Append(PostCreateTable(table)).Append("\n\n").ToString();
    }

    /// <summary>
    /// Ports <c>get_column_specification</c> (lines 7634-7661) for agate-sql's columns: the quoted name, a space, the
    /// type, and <c> NOT NULL</c> when the column is not nullable.
    /// </summary>
    /// <param name="column">The column.</param>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The column's line.</returns>
    protected virtual string GetColumnSpecification(SqlColumn column, SqlDialect dialect)
    {
        ArgumentNullException.ThrowIfNull(column);
        ArgumentNullException.ThrowIfNull(dialect);
        string specification = dialect.Preparer.FormatColumn(column) + " " + dialect.TypeCompiler.Process(column.Type);
        return column.Nullable ? specification : specification + " NOT NULL";
    }

    /// <summary>Ports <c>create_table_suffix</c> (lines 7663-7664): nothing.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The text between the table name and <c>(</c>.</returns>
    protected virtual string CreateTableSuffix(SqlTable table) => string.Empty;

    /// <summary>Ports <c>post_create_table</c> (lines 7666-7667): nothing.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The text after the closing parenthesis.</returns>
    protected virtual string PostCreateTable(SqlTable table) => string.Empty;

    /// <summary>
    /// Ports <c>create_table_constraints</c> (lines 7414-7451) for agate-sql's tables: the one <c>UniqueConstraint</c>,
    /// or nothing.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The constraint line, or an empty string.</returns>
    protected virtual string CreateTableConstraints(SqlTable table, SqlDialect dialect)
    {
        ArgumentNullException.ThrowIfNull(table);
        return table.UniqueConstraint.Count == 0 ? string.Empty : VisitUniqueConstraint(table.UniqueConstraint, dialect);
    }

    /// <summary>
    /// Ports <c>visit_unique_constraint</c> (lines 7726-7734) for an unnamed, not deferrable constraint, over
    /// <c>define_unique_body</c> (lines 7783-7790): <c>UNIQUE </c>, the distinct clause, then the quoted column names in
    /// parentheses, joined by <c>, </c>.
    /// </summary>
    /// <param name="columns">The constraint's columns.</param>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The constraint's text.</returns>
    protected virtual string VisitUniqueConstraint(IReadOnlyList<SqlColumn> columns, SqlDialect dialect)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(dialect);
        return "UNIQUE " + DefineUniqueConstraintDistinct() + "(" + string.Join(", ", columns.Select(column => dialect.Preparer.Quote(column.Name))) + ")";
    }

    /// <summary>Ports <c>define_unique_constraint_distinct</c> (lines 7794-7797): nothing.</summary>
    /// <returns>The text between <c>UNIQUE </c> and the column list.</returns>
    protected virtual string DefineUniqueConstraintDistinct() => string.Empty;

    /// <summary>Ports <c>visit_create_column</c> (lines 7399-7412) inside the <c>try</c> of lines 7320-7334, which names the table and column in a <c>CompileError</c>.</summary>
    private string CreateColumn(SqlTable table, SqlColumn column, SqlDialect dialect)
    {
        try
        {
            return GetColumnSpecification(column, dialect);
        }
        catch (SqlCompileException error)
        {
            throw new SqlCompileException($"(in table '{table.Name}', column '{column.Name}'): {error.Message}");
        }
    }
}
