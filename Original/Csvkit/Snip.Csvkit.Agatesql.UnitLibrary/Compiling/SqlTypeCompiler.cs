using System.Globalization;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Compiling;

/// <summary>
/// SQLAlchemy 2.1.10's <c>GenericTypeCompiler</c> (<c>lib/sqlalchemy/sql/compiler.py</c> lines 7865-8135), for the
/// types agate-sql gives a column. A dialect whose type compiler renders a type otherwise overrides its visit method,
/// as SQLAlchemy's dialect type compilers subclass this one.
/// </summary>
public class SqlTypeCompiler
{
    /// <summary>Ports <c>TypeCompiler.process</c>: renders a type through its visit method.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The type's DDL text.</returns>
    public string Process(SqlType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return type.Compile(this);
    }

    /// <summary>Ports <c>visit_VARCHAR</c> (lines 7967-7973) over <c>_render_string_type</c> (lines 7929-7944): <c>VARCHAR</c>, then <c>(length)</c> when the length is truthy.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public virtual string VisitVarchar(SqlVarcharType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return RenderStringType("VARCHAR", type.Length);
    }

    /// <summary>Ports <c>visit_TEXT</c> (lines 7985-7991) for a <c>TEXT</c> with no length: <c>TEXT</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public virtual string VisitText(SqlTextType type) => "TEXT";

    /// <summary>Ports <c>visit_DECIMAL</c> (lines 7891-7900): <c>DECIMAL</c>, <c>DECIMAL(p)</c> or <c>DECIMAL(p, s)</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public virtual string VisitDecimal(SqlDecimalType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (type.Precision is null)
        {
            return "DECIMAL";
        }

        return type.Scale is null
            ? string.Create(CultureInfo.InvariantCulture, $"DECIMAL({type.Precision})")
            : string.Create(CultureInfo.InvariantCulture, $"DECIMAL({type.Precision}, {type.Scale})");
    }

    /// <summary>Ports <c>visit_FLOAT</c> (lines 7866-7867): <c>FLOAT</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public virtual string VisitFloat(SqlFloatType type) => "FLOAT";

    /// <summary>Ports <c>visit_BOOLEAN</c> (lines 8006-8007): <c>BOOLEAN</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public virtual string VisitBoolean(SqlBooleanType type) => "BOOLEAN";

    /// <summary>Ports <c>visit_DATE</c> (lines 7917-7918): <c>DATE</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public virtual string VisitDate(SqlDateType type) => "DATE";

    /// <summary>Ports <c>visit_TIMESTAMP</c> (lines 7911-7912): <c>TIMESTAMP</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public virtual string VisitTimestamp(SqlTimestampType type) => "TIMESTAMP";

    /// <summary>Ports <c>visit_DATETIME</c> (lines 7914-7915): <c>DATETIME</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public virtual string VisitDateTime(SqlDateTimeType type) => "DATETIME";

    /// <summary>
    /// Ports <c>visit_type_decorator</c> (lines 8085-8088) for <c>Interval</c>: a dialect with no interval type of its
    /// own adapts nothing (<c>TypeDecorator.type_engine</c>, <c>type_api.py</c> lines 1959-1974), so the type renders as
    /// its <c>impl</c>, a generic <c>DateTime</c>, through <c>visit_datetime</c> and <c>visit_DATETIME</c>.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public virtual string VisitInterval(SqlIntervalType type) => VisitDateTime(new SqlDateTimeType());

    /// <summary>
    /// SQL Server's <c>BIT</c>, which agate-sql gives only <c>mssql</c>, whose type compiler renders it. The base renders
    /// what SQLAlchemy's default string compiler gives a type it has no visit method for: an all-capitals class name as it
    /// is (<c>StrSQLTypeCompiler._visit_unknown</c>, compiler.py lines 8111-8115).
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><c>BIT</c>.</returns>
    public virtual string VisitBit(SqlBitType type) => "BIT";

    /// <summary>PostgreSQL's <c>INTERVAL</c>, which agate-sql gives only <c>postgresql</c>; the base renders <c>INTERVAL</c>, as <see cref="VisitBit"/> says.</summary>
    /// <param name="type">The type.</param>
    /// <returns><c>INTERVAL</c>.</returns>
    public virtual string VisitPostgresqlInterval(SqlPostgresqlIntervalType type) => "INTERVAL";

    /// <summary>Oracle's <c>INTERVAL</c>, which agate-sql gives only <c>oracle</c>; the base renders <c>INTERVAL</c>, as <see cref="VisitBit"/> says.</summary>
    /// <param name="type">The type.</param>
    /// <returns><c>INTERVAL</c>.</returns>
    public virtual string VisitOracleInterval(SqlOracleIntervalType type) => "INTERVAL";

    /// <summary>
    /// Ports <c>_render_string_type</c> with no collation (lines 7929-7944): the name, then <c>(length)</c> when the
    /// length is truthy, written as Python's <c>str()</c> of it.
    /// </summary>
    /// <param name="name">The type name.</param>
    /// <param name="length">The length, or <see langword="null"/>.</param>
    /// <returns>The DDL text.</returns>
    protected static string RenderStringType(string name, PythonDecimal? length) =>
        length is not null && IsTruthy(length) ? name + "(" + length.ToString() + ")" : name;

    /// <summary><c>if length:</c> on a decimal - a finite zero (of either sign) is false; anything else, a NaN too, is true.</summary>
    private static bool IsTruthy(PythonDecimal length) =>
        length.Kind != PythonDecimalKind.Finite || length.Coefficient != "0";
}
