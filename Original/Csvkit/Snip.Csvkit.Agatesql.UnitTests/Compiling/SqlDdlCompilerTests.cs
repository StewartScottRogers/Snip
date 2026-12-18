using Snip.Csvkit.Agatesql.Dialects;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Compiling;

/// <summary>Pins SQLAlchemy 2.1.10's <c>DDLCompiler.visit_create_table</c> (<c>sql/compiler.py</c> lines 7295-7345) before agate-sql strips it.</summary>
[TestClass]
public sealed class SqlDdlCompilerTests
{
    /// <summary>The unstripped text: a leading newline, and <c>\n)</c> followed by a blank line.</summary>
    [TestMethod]
    public void CreateTable_Columns_WritesLeadingNewlineAndTrailingBlankLine()
    {
        SqlTable table = new("t", null, [new SqlColumn("a", new SqlFloatType(), Nullable: false), new SqlColumn("b", new SqlDateType(), Nullable: true)], []);

        string text = new SqlDdlCompiler().CreateTable(table, SqlDialectRegistry.Default);

        Assert.AreEqual("\nCREATE TABLE t (\n\ta FLOAT NOT NULL, \n\tb DATE\n)\n\n", text);
    }

    /// <summary>A constraint with no columns before it follows <c>(</c> on the first separator, a newline.</summary>
    [TestMethod]
    public void CreateTable_OnlyConstraint_UsesFirstSeparator()
    {
        SqlColumn column = new("a", new SqlFloatType(), Nullable: true);
        SqlTable table = new("t", null, [], [column]);

        string text = new SqlDdlCompiler().CreateTable(table, SqlDialectRegistry.Default);

        Assert.AreEqual("\nCREATE TABLE t (\n\tUNIQUE (a)\n)\n\n", text);
    }

    /// <summary>A dialect's suffix, table options and distinct clause go where SQLAlchemy puts them (lines 7310-7312, 7343, 7783-7790).</summary>
    [TestMethod]
    public void CreateTable_OverriddenHooks_PlaceTheirText()
    {
        SqlColumn column = new("a", new SqlFloatType(), Nullable: true);
        SqlTable table = new("t", null, [column], [column]);
        SqlDialect dialect = new("test", new SqlIdentifierPreparer(GenericReservedWords.Words), new SqlTypeCompiler(), new HookedDdlCompiler());

        string text = dialect.CompileCreateTable(table);

        Assert.AreEqual("\nCREATE TABLE t SUFFIX (\n\ta FLOAT, \n\tUNIQUE NULLS NOT DISTINCT (a)\n) OPTIONS\n\n", text);
    }

    /// <summary>A placeholder token in the table name raises <c>CompileError</c> without the column wrapper.</summary>
    [TestMethod]
    public void CreateTable_TableNameWithToken_ThrowsPlainCompileError()
    {
        SqlTable table = new("__[X_", null, [], []);

        SqlCompileException error = Assert.ThrowsExactly<SqlCompileException>(() => new SqlDdlCompiler().CreateTable(table, SqlDialectRegistry.Default));

        Assert.AreEqual("Identifier '__[X_' contains '__[X_', which is reserved for SQLAlchemy placeholder tokens", error.Message);
    }

    /// <summary>Null arguments are refused.</summary>
    [TestMethod]
    public void Methods_NullArguments_Throw()
    {
        SqlTable table = new("t", null, [], []);
        NullCheckingDdlCompiler compiler = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.CreateTable(null!, SqlDialectRegistry.Default));
        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.CreateTable(table, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.ColumnSpecification(null!, SqlDialectRegistry.Default));
        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.ColumnSpecification(new SqlColumn("a", new SqlFloatType(), true), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.Constraints(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.Unique(null!, SqlDialectRegistry.Default));
        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.Unique([], null!));
    }

    private sealed class HookedDdlCompiler : SqlDdlCompiler
    {
        protected override string CreateTableSuffix(SqlTable table) => "SUFFIX";

        protected override string PostCreateTable(SqlTable table) => " OPTIONS";

        protected override string DefineUniqueConstraintDistinct() => "NULLS NOT DISTINCT ";
    }

    private sealed class NullCheckingDdlCompiler : SqlDdlCompiler
    {
        public string ColumnSpecification(SqlColumn column, SqlDialect dialect) => GetColumnSpecification(column, dialect);

        public string Constraints(SqlTable table) => CreateTableConstraints(table, SqlDialectRegistry.Default);

        public string Unique(IReadOnlyList<SqlColumn> columns, SqlDialect dialect) => VisitUniqueConstraint(columns, dialect);
    }
}
