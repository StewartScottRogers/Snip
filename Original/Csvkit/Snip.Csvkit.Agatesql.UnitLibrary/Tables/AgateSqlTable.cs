using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Tables;

/// <summary>
/// agate-sql 0.7.3's <c>make_sql_table</c> and <c>make_sql_column</c> (<c>agatesql/table.py</c> lines 150-238): the
/// SQLAlchemy table an agate table becomes, its column types chosen by <c>SQL_TYPE_MAP</c> and the dialect maps
/// (lines 20-45, 188-191), and its lengths, precisions and NOT NULL by the dialect name and the data.
/// </summary>
public static class AgateSqlTable
{
    /// <summary><c>dialect in ('ingres', 'mysql')</c> (line 199): the dialects whose text columns get a length.</summary>
    private static readonly string[] LengthDialects = ["ingres", "mysql"];

    /// <summary><c>dialect in ('ingres', 'mssql', 'mysql', 'oracle')</c> (line 215): the dialects whose numbers get a precision and scale.</summary>
    private static readonly string[] PrecisionDialects = ["ingres", "mssql", "mysql", "oracle"];

    /// <summary>The longest <c>VARCHAR</c> on <c>mysql</c>: 65,535 bytes divided by 3 (line 203).</summary>
    private static readonly BigInteger MysqlVarcharLimit = new(21844);

    /// <summary>The longest <c>VARCHAR</c> on <c>ingres</c>: 32,000 bytes divided by 3 (line 205).</summary>
    private static readonly BigInteger IngresVarcharLimit = new(10666);

    /// <summary>
    /// <c>SQL_TYPE_MAP</c> (lines 20-27) with lines 188-191's dialect entries, by agate type: csvkit's six types are
    /// sealed, so <c>isinstance</c> is the exact type.
    /// </summary>
    private static readonly Dictionary<Type, Func<string?, SqlDecimalType?, SqlType>> SqlTypeMap = new()
    {
        [typeof(AgateBoolean)] = (dialect, _) => BooleanType(dialect),
        [typeof(AgateNumber)] = NumberType,
        [typeof(AgateDate)] = (_, _) => new SqlDateType(),
        [typeof(AgateDateTime)] = (dialect, _) => DateTimeType(dialect),
        [typeof(AgateTimeDelta)] = (dialect, _) => IntervalType(dialect),
        [typeof(AgateText)] = (_, _) => new SqlVarcharType(null),
    };

    /// <summary>
    /// Ports <c>make_sql_table</c> (lines 180-238): one column per agate column, in order, then the UNIQUE constraint
    /// on the named columns when any are named.
    /// </summary>
    /// <param name="table">The agate table.</param>
    /// <param name="options">The table name, dialect and constraint options.</param>
    /// <returns>The SQL table.</returns>
    /// <exception cref="PythonException">
    /// <c>ArgumentError</c> for a blank column name, <c>ConstraintColumnNotFoundError</c> for a UNIQUE column the
    /// table lacks, or <c>ValueError</c> for a column type agate-sql does not map.
    /// </exception>
    public static SqlTable Make(AgateTable table, AgateSqlTableOptions options)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(options);
        List<SqlColumn> columns = [.. table.ColumnNames.Select((_, index) => MakeColumn(table, index, options))];
        return new SqlTable(options.TableName, options.DbSchema, columns, UniqueConstraintColumns(columns, options));
    }

    /// <summary>
    /// Lines 193-233: with constraints, a text column's length on <c>ingres</c> and <c>mysql</c>, a number's precision
    /// and scale on <c>ingres</c>, <c>mssql</c>, <c>mysql</c> and <c>oracle</c>, and <c>nullable</c> from
    /// <c>HasNulls</c> for every column but a DateTime; then <c>make_sql_column</c>.
    /// </summary>
    private static SqlColumn MakeColumn(AgateTable table, int index, AgateSqlTableOptions options)
    {
        string name = table.ColumnNames[index];
        AgateDataType dataType = table.ColumnTypes[index];
        if (name.Length == 0)
        {
            throw new PythonException("ArgumentError", "Column must be constructed with a non-blank name or assign a non-blank .name before adding to a Table.");
        }

        if (!options.Constraints)
        {
            return new SqlColumn(name, MapType(dataType, options.Dialect, null), Nullable: true);
        }

        SqlType type = TextLengthType(table, index, dataType, options)
            ?? MapType(dataType, options.Dialect, NumberPrecision(table, index, dataType, options.Dialect));
        bool nullable = dataType is AgateDateTime || AgateSqlAggregations.HasNulls(table, index);
        return new SqlColumn(name, type, nullable);
    }

    /// <summary>
    /// Lines 199-210: on <c>ingres</c> and <c>mysql</c>, a text column whose longest value times the multiplier passes
    /// the dialect's <c>VARCHAR</c> limit is <c>TEXT</c>; otherwise it is a <c>VARCHAR</c> of that length, or of
    /// <c>min_col_len</c> when the length is smaller. <see langword="null"/> elsewhere.
    /// </summary>
    private static SqlType? TextLengthType(AgateTable table, int index, AgateDataType dataType, AgateSqlTableOptions options)
    {
        if (dataType is not AgateText || !LengthDialects.Contains(options.Dialect))
        {
            return null;
        }

        AgateSqlLength length = AgateSqlLength.Multiply(AgateSqlAggregations.MaxLength(table, index), options.ColLenMultiplier);
        BigInteger limit = options.Dialect == "mysql" ? MysqlVarcharLimit : IngresVarcharLimit;
        if (length.Value > limit)
        {
            return new SqlTextType();
        }

        return new SqlVarcharType(length.Value >= options.MinColLen ? length.Decimal : AgateSqlLength.FromInteger(options.MinColLen).Decimal);
    }

    /// <summary>Lines 215-225: precision 38 and the column's <c>MaxPrecision</c> as scale for a number on <c>ingres</c>, <c>mssql</c>, <c>mysql</c> and <c>oracle</c>.</summary>
    private static SqlDecimalType? NumberPrecision(AgateTable table, int index, AgateDataType dataType, string? dialect) =>
        dataType is AgateNumber && PrecisionDialects.Contains(dialect)
            ? new SqlDecimalType(38, AgateSqlAggregations.MaxPrecision(table, index))
            : null;

    /// <summary>
    /// <c>SQL_TYPE_MAP</c> as lines 188-191 set it for the dialect, applied by <c>make_sql_column</c> (lines 165-172):
    /// Boolean, Number, Date, DateTime, TimeDelta and Text, each with no arguments but a number's precision.
    /// </summary>
    private static SqlType MapType(AgateDataType dataType, string? dialect, SqlDecimalType? number) =>
        SqlTypeMap.TryGetValue(dataType.GetType(), out Func<string?, SqlDecimalType?, SqlType>? map)
            ? map(dialect, number)
            : throw new PythonException("ValueError", "Unsupported column type: " + dataType.GetType().Name);

    /// <summary><c>BOOLEAN_MAP.get(dialect, BOOLEAN)</c> (lines 33-35, 188).</summary>
    private static SqlType BooleanType(string? dialect) => dialect == "mssql" ? new SqlBitType() : new SqlBooleanType();

    /// <summary><c>DATETIME_MAP.get(dialect, TIMESTAMP)</c> (lines 29-31, 189).</summary>
    private static SqlType DateTimeType(string? dialect) => dialect == "mssql" ? new SqlDateTimeType() : new SqlTimestampType();

    /// <summary><c>NUMBER_MAP.get(dialect, DECIMAL)</c> (lines 37-40, 190).</summary>
    private static SqlType NumberType(string? dialect, SqlDecimalType? number) =>
        dialect is "crate" or "sqlite" ? new SqlFloatType() : number ?? new SqlDecimalType(null, null);

    /// <summary><c>INTERVAL_MAP.get(dialect, Interval)</c> (lines 42-45, 191).</summary>
    private static SqlType IntervalType(string? dialect) => dialect switch
    {
        "postgresql" => new SqlPostgresqlIntervalType(),
        "oracle" => new SqlOracleIntervalType(),
        _ => new SqlIntervalType(),
    };

    /// <summary>
    /// Lines 235-236 and SQLAlchemy's <c>ColumnCollectionMixin._col_expressions</c> (<c>sql/schema.py</c> lines
    /// 5118-5138): each named column, once, in the order named; a name the table lacks raises.
    /// </summary>
    private static List<SqlColumn> UniqueConstraintColumns(List<SqlColumn> columns, AgateSqlTableOptions options)
    {
        List<SqlColumn> unique = [];
        foreach (string name in options.UniqueConstraint)
        {
            SqlColumn column = columns.Find(candidate => candidate.Name == name)
                ?? throw new PythonException("ConstraintColumnNotFoundError", $"Can't create UniqueConstraint on table '{options.TableName}': no column named '{name}' is present.");
            if (!unique.Contains(column))
            {
                unique.Add(column);
            }
        }

        return unique;
    }
}
