using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Compiling;

/// <summary>Pins SQLAlchemy 2.1.10's <c>GenericTypeCompiler</c> (<c>sql/compiler.py</c> lines 7865-8135) for agate-sql's types.</summary>
[TestClass]
public sealed class SqlTypeCompilerTests
{
    private readonly SqlTypeCompiler compiler = new();

    /// <summary>Each type without arguments renders its upper-case name; <c>Interval</c> renders its <c>DateTime</c> impl.</summary>
    [TestMethod]
    public void Process_TypesWithoutArguments_WriteTheirNames()
    {
        Assert.AreEqual("FLOAT", compiler.Process(new SqlFloatType()));
        Assert.AreEqual("BOOLEAN", compiler.Process(new SqlBooleanType()));
        Assert.AreEqual("DATE", compiler.Process(new SqlDateType()));
        Assert.AreEqual("TIMESTAMP", compiler.Process(new SqlTimestampType()));
        Assert.AreEqual("DATETIME", compiler.Process(new SqlDateTimeType()));
        Assert.AreEqual("DATETIME", compiler.Process(new SqlIntervalType()));
        Assert.AreEqual("TEXT", compiler.Process(new SqlTextType()));
    }

    /// <summary><c>visit_DECIMAL</c> (lines 7891-7900): no precision, precision alone, precision and scale.</summary>
    [TestMethod]
    [DataRow(null, null, "DECIMAL")]
    [DataRow(38, null, "DECIMAL(38)")]
    [DataRow(38, 3, "DECIMAL(38, 3)")]
    [DataRow(38, -2, "DECIMAL(38, -2)")]
    public void Process_Decimal_WritesPrecisionAndScale(int? precision, int? scale, string expected)
    {
        Assert.AreEqual(expected, compiler.Process(new SqlDecimalType(precision, scale)));
    }

    /// <summary><c>_render_string_type</c> (lines 7929-7944): <c>(length)</c> only for a truthy length; <c>0</c> and <c>-0</c> are falsy, NaN is truthy.</summary>
    [TestMethod]
    [DataRow(null, "VARCHAR")]
    [DataRow("0", "VARCHAR")]
    [DataRow("-0", "VARCHAR")]
    [DataRow("12", "VARCHAR(12)")]
    [DataRow("1.000000000000000000000000000E+31", "VARCHAR(1.000000000000000000000000000E+31)")]
    [DataRow("NaN", "VARCHAR(NaN)")]
    public void Process_Varchar_WritesTruthyLength(string? length, string expected)
    {
        PythonDecimal? value = length is null ? null : PythonDecimal.Parse(length);

        Assert.AreEqual(expected, compiler.Process(new SqlVarcharType(value)));
    }

    /// <summary>The dialect-only types render as SQLAlchemy's default string compiler renders a type it has no visit for: the class name (compiler.py lines 8111-8115).</summary>
    [TestMethod]
    public void Process_DialectOnlyTypes_WriteTheirClassNames()
    {
        Assert.AreEqual("BIT", compiler.Process(new SqlBitType()));
        Assert.AreEqual("INTERVAL", compiler.Process(new SqlPostgresqlIntervalType()));
        Assert.AreEqual("INTERVAL", compiler.Process(new SqlOracleIntervalType()));
    }

    /// <summary>Null arguments are refused.</summary>
    [TestMethod]
    public void Visits_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.Process(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.VisitVarchar(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.VisitDecimal(null!));
    }

    /// <summary>Every type refuses a null compiler.</summary>
    [TestMethod]
    public void Compile_NullCompiler_Throws()
    {
        SqlType[] types =
        [
            new SqlVarcharType(null), new SqlTextType(), new SqlDecimalType(null, null), new SqlFloatType(), new SqlBooleanType(),
            new SqlBitType(), new SqlDateType(), new SqlTimestampType(), new SqlDateTimeType(), new SqlIntervalType(),
            new SqlPostgresqlIntervalType(), new SqlOracleIntervalType(),
        ];

        foreach (SqlType type in types)
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => type.Compile(null!));
        }
    }
}
