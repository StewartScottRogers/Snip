using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Dialects;

/// <summary>
/// A SQLAlchemy dialect as <c>CreateTable(...).compile(dialect=...)</c> uses it: its name, its identifier preparer,
/// its type compiler and its DDL compiler. Each dialect is one file in <c>Dialects/</c> that registers itself with
/// <see cref="SqlDialectRegistry"/>.
/// </summary>
/// <param name="name">The dialect's name (<c>Dialect.name</c>), as <c>--dialect</c> takes it.</param>
/// <param name="preparer">The identifier preparer (<c>Dialect.preparer</c>).</param>
/// <param name="typeCompiler">The type compiler (<c>Dialect.type_compiler_cls</c>).</param>
/// <param name="ddlCompiler">The DDL compiler (<c>Dialect.ddl_compiler</c>).</param>
public sealed class SqlDialect(string name, SqlIdentifierPreparer preparer, SqlTypeCompiler typeCompiler, SqlDdlCompiler ddlCompiler)
{
    /// <summary>Gets the dialect's name.</summary>
    public string Name { get; } = name;

    /// <summary>Gets the identifier preparer.</summary>
    public SqlIdentifierPreparer Preparer { get; } = preparer;

    /// <summary>Gets the type compiler.</summary>
    public SqlTypeCompiler TypeCompiler { get; } = typeCompiler;

    /// <summary>Gets the DDL compiler.</summary>
    public SqlDdlCompiler DdlCompiler { get; } = ddlCompiler;

    /// <summary>Compiles a <c>CREATE TABLE</c> for the table, as <c>str(CreateTable(table).compile(dialect=this))</c>.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The statement, with SQLAlchemy's leading newline and trailing blank line.</returns>
    public string CompileCreateTable(SqlTable table) => DdlCompiler.CreateTable(table, this);
}
