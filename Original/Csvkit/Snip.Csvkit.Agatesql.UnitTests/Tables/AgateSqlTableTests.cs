using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Tables;

/// <summary>
/// Pins agate-sql 0.7.3's <c>make_sql_table</c> (<c>agatesql/table.py</c> lines 180-238): the SQL types, lengths,
/// precisions, NOT NULL and UNIQUE columns it chooses, before any dialect compiles them.
/// </summary>
[TestClass]
public sealed class AgateSqlTableTests
{
    /// <summary>The table name and <c>--db-schema</c> pass through (line 186).</summary>
    [TestMethod]
    public void Make_NameAndSchema_KeepsBoth()
    {
        AgateTable table = AgateTables.Create([], []);

        SqlTable sqlTable = AgateSqlTable.Make(table, new AgateSqlTableOptions("t") { DbSchema = "s" });

        Assert.AreEqual("t", sqlTable.Name);
        Assert.AreEqual("s", sqlTable.Schema);
        Assert.IsEmpty(sqlTable.Columns);
        Assert.IsEmpty(sqlTable.UniqueConstraint);
    }

    /// <summary>
    /// The dialect maps (lines 29-45, 188-191): <c>mssql</c> gives Boolean <c>BIT</c> and DateTime <c>DATETIME</c>,
    /// <c>postgresql</c> and <c>oracle</c> their own <c>INTERVAL</c>, <c>crate</c> and <c>sqlite</c> Number <c>FLOAT</c>.
    /// </summary>
    [TestMethod]
    [DataRow("mssql", typeof(SqlBitType), typeof(SqlDecimalType), typeof(SqlDateTimeType), typeof(SqlIntervalType))]
    [DataRow("postgresql", typeof(SqlBooleanType), typeof(SqlDecimalType), typeof(SqlTimestampType), typeof(SqlPostgresqlIntervalType))]
    [DataRow("oracle", typeof(SqlBooleanType), typeof(SqlDecimalType), typeof(SqlTimestampType), typeof(SqlOracleIntervalType))]
    [DataRow("crate", typeof(SqlBooleanType), typeof(SqlFloatType), typeof(SqlTimestampType), typeof(SqlIntervalType))]
    [DataRow("sqlite", typeof(SqlBooleanType), typeof(SqlFloatType), typeof(SqlTimestampType), typeof(SqlIntervalType))]
    [DataRow(null, typeof(SqlBooleanType), typeof(SqlDecimalType), typeof(SqlTimestampType), typeof(SqlIntervalType))]
    public void Make_Dialect_MapsTypesAsAgateSql(string? dialect, Type boolean, Type number, Type dateTime, Type interval)
    {
        AgateTable table = AgateTables.Create(
            ["b", "n", "d", "dt", "td", "t"],
            [new AgateBoolean(), new AgateNumber(), new AgateDate(), new AgateDateTime(), new AgateTimeDelta(), new AgateText()],
            new object?[] { null, null, null, null, null, null });

        SqlTable sqlTable = AgateSqlTable.Make(table, new AgateSqlTableOptions("t") { Dialect = dialect, Constraints = false });

        Type[] expected = [boolean, number, typeof(SqlDateType), dateTime, interval, typeof(SqlVarcharType)];
        CollectionAssert.AreEqual(expected, sqlTable.Columns.Select(column => column.Type.GetType()).ToArray());
    }

    /// <summary>
    /// On <c>mysql</c> a number gets precision 38 and its <c>MaxPrecision</c> as scale (lines 215-225) and text a
    /// length (line 210): agate-sql's <c>test_to_sql_create_statement_with_schema</c> pins <c>DECIMAL(38, 3)</c> and
    /// <c>VARCHAR(1)</c> (test_agatesql.py lines 144-149), and a None makes the column nullable (line 230).
    /// </summary>
    [TestMethod]
    public void Make_MysqlAgateSqlTestTable_GivesPrecisionScaleAndLength()
    {
        AgateTable table = AgateTables.AgateSqlTestTable();

        SqlTable sqlTable = AgateSqlTable.Make(table, new AgateSqlTableOptions("test_table") { Dialect = "mysql" });

        Assert.AreEqual(new SqlDecimalType(38, 3), sqlTable.Columns[0].Type);
        Assert.IsTrue(sqlTable.Columns[0].Nullable);
        Assert.AreEqual("1", ((SqlVarcharType)sqlTable.Columns[1].Type).Length!.ToString());
        Assert.IsFalse(sqlTable.Columns[1].Nullable);
    }

    /// <summary>
    /// <c>--min-col-len</c>: a shorter length takes the minimum, as agate-sql's <c>test_to_sql_create_statement_zero_width</c>
    /// shows with the default 1 (test_agatesql.py lines 162-174).
    /// </summary>
    [TestMethod]
    [DataRow(1, "1")]
    [DataRow(10, "10")]
    [DataRow(0, "0")]
    public void Make_MysqlEmptyText_TakesMinColLen(int minColLen, string expected)
    {
        AgateTable table = AgateTables.Create(["name"], [new AgateText()], [null], [null]);

        SqlTable sqlTable = AgateSqlTable.Make(table, new AgateSqlTableOptions("t") { Dialect = "mysql", MinColLen = minColLen });

        Assert.AreEqual(expected, ((SqlVarcharType)sqlTable.Columns[0].Type).Length!.ToString());
    }

    /// <summary>
    /// <c>--col-len-multiplier</c>: the longest value, counted in code points (<c>MaxLength</c>), times the multiplier,
    /// kept when at least <c>--min-col-len</c> (lines 200, 210).
    /// </summary>
    [TestMethod]
    [DataRow(3, 1, "6")]
    [DataRow(3, 7, "7")]
    [DataRow(-1, -5, "-2")]
    [DataRow(-1, 1, "1")]
    public void Make_MysqlText_MultipliesLongestLength(int multiplier, int minColLen, string expected)
    {
        AgateTable table = AgateTables.Create(["name"], [new AgateText()], ["\U0001F44Da"], ["b"]);

        SqlTable sqlTable = AgateSqlTable.Make(table, new AgateSqlTableOptions("t") { Dialect = "mysql", ColLenMultiplier = multiplier, MinColLen = minColLen });

        Assert.AreEqual(expected, ((SqlVarcharType)sqlTable.Columns[0].Type).Length!.ToString());
    }

    /// <summary>
    /// Past 21,844 characters on <c>mysql</c> or 10,666 on <c>ingres</c> a text column is <c>TEXT</c> (lines 201-207);
    /// agate-sql's <c>test_to_sql_create_statement_wide_width</c> pins 21,845 on mysql (test_agatesql.py lines 176-188).
    /// </summary>
    [TestMethod]
    [DataRow("mysql", 21845, true)]
    [DataRow("mysql", 21844, false)]
    [DataRow("ingres", 10667, true)]
    [DataRow("ingres", 10666, false)]
    public void Make_LongText_IsTextPastTheDialectsLimit(string dialect, int length, bool isText)
    {
        AgateTable table = AgateTables.Create(["name"], [new AgateText()], [new string('x', length)]);

        SqlTable sqlTable = AgateSqlTable.Make(table, new AgateSqlTableOptions("t") { Dialect = dialect });

        Assert.AreEqual(isText, sqlTable.Columns[0].Type is SqlTextType);
    }

    /// <summary>Only <c>ingres</c> and <c>mysql</c> give text a length (line 199), and only with constraints.</summary>
    [TestMethod]
    [DataRow("postgresql", true)]
    [DataRow("mysql", false)]
    public void Make_TextWithoutLength_HasNoLength(string dialect, bool constraints)
    {
        AgateTable table = AgateTables.Create(["name"], [new AgateText()], ["abc"]);

        SqlTable sqlTable = AgateSqlTable.Make(table, new AgateSqlTableOptions("t") { Dialect = dialect, Constraints = constraints });

        Assert.AreEqual(new SqlVarcharType(null), sqlTable.Columns[0].Type);
    }

    /// <summary>Precision and scale come only on <c>ingres</c>, <c>mssql</c>, <c>mysql</c> and <c>oracle</c> (line 215).</summary>
    [TestMethod]
    [DataRow("ingres", true)]
    [DataRow("mssql", true)]
    [DataRow("oracle", true)]
    [DataRow("postgresql", false)]
    public void Make_Number_HasPrecisionOnlyOnSomeDialects(string dialect, bool hasPrecision)
    {
        AgateTable table = AgateTables.Create(["n"], [new AgateNumber()], [AgateTables.Number("1.5")]);

        SqlTable sqlTable = AgateSqlTable.Make(table, new AgateSqlTableOptions("t") { Dialect = dialect });

        Assert.AreEqual(hasPrecision ? new SqlDecimalType(38, 1) : new SqlDecimalType(null, null), sqlTable.Columns[0].Type);
    }

    /// <summary>A DateTime column is always nullable (lines 227-230), even with no None.</summary>
    [TestMethod]
    public void Make_DateTimeWithoutNulls_IsNullable()
    {
        AgateTable table = AgateTables.Create(["dt"], [new AgateDateTime()], [new PythonDateTime(new DateTime(2020, 1, 1), null)]);

        SqlTable sqlTable = AgateSqlTable.Make(table, new AgateSqlTableOptions("t"));

        Assert.IsTrue(sqlTable.Columns[0].Nullable);
    }

    /// <summary>The UNIQUE columns are each taken once, in the order named (SQLAlchemy's <c>DedupeColumnCollection</c>).</summary>
    [TestMethod]
    public void Make_UniqueConstraintRepeatsAColumn_KeepsItOnce()
    {
        AgateTable table = AgateTables.Create(["a", "b"], [new AgateText(), new AgateText()], ["x", "y"]);

        SqlTable sqlTable = AgateSqlTable.Make(table, new AgateSqlTableOptions("t") { UniqueConstraint = ["b", "a", "b"] });

        CollectionAssert.AreEqual(new[] { "b", "a" }, sqlTable.UniqueConstraint.Select(column => column.Name).ToArray());
    }

    /// <summary>
    /// A UNIQUE column the table lacks raises SQLAlchemy's <c>ConstraintColumnNotFoundError</c> (<c>sql/schema.py</c>
    /// lines 5133-5138); <c>--unique-constraint a,</c> names the empty column.
    /// </summary>
    [TestMethod]
    [DataRow("c")]
    [DataRow("")]
    public void Make_UniqueConstraintUnknownColumn_Throws(string name)
    {
        AgateTable table = AgateTables.Create(["a"], [new AgateText()], ["x"]);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateSqlTable.Make(table, new AgateSqlTableOptions("foo") { UniqueConstraint = ["a", name] }));

        Assert.AreEqual("ConstraintColumnNotFoundError", error.TypeName);
        Assert.AreEqual($"Can't create UniqueConstraint on table 'foo': no column named '{name}' is present.", error.Message);
    }

    /// <summary>A blank column name is refused by SQLAlchemy's <c>Column._set_parent</c> (schema.py lines 2607-2611).</summary>
    [TestMethod]
    public void Make_BlankColumnName_ThrowsArgumentError()
    {
        AgateTable table = AgateTables.Create([string.Empty], [new AgateText()], ["x"]);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateSqlTable.Make(table, new AgateSqlTableOptions("t")));

        Assert.AreEqual("ArgumentError", error.TypeName);
        Assert.AreEqual("Column must be constructed with a non-blank name or assign a non-blank .name before adding to a Table.", error.Message);
    }

    /// <summary>A type agate-sql does not map raises <c>ValueError</c> (lines 171-172).</summary>
    [TestMethod]
    public void Make_UnmappedType_ThrowsValueError()
    {
        AgateTable table = AgateTables.Create(["a"], [new UnmappedType()], ["x"]);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateSqlTable.Make(table, new AgateSqlTableOptions("t")));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("Unsupported column type: UnmappedType", error.Message);
    }

    /// <summary>Null arguments are refused.</summary>
    [TestMethod]
    public void Make_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => AgateSqlTable.Make(null!, new AgateSqlTableOptions("t")));
        Assert.ThrowsExactly<ArgumentNullException>(() => AgateSqlTable.Make(AgateTables.Create([], []), null!));
    }

    /// <summary>The defaults csvsql's options give (<c>make_sql_table</c>'s signature, lines 180-181).</summary>
    [TestMethod]
    public void Options_Defaults_MatchAgateSql()
    {
        AgateSqlTableOptions options = new("t");

        Assert.IsNull(options.Dialect);
        Assert.IsNull(options.DbSchema);
        Assert.IsTrue(options.Constraints);
        Assert.IsEmpty(options.UniqueConstraint);
        Assert.AreEqual(BigInteger.One, options.MinColLen);
        Assert.AreEqual(BigInteger.One, options.ColLenMultiplier);
    }

    private sealed class UnmappedType() : AgateDataType(null)
    {
        public override object? Cast(string? value) => value;
    }
}
