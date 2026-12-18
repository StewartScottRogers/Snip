using System.Numerics;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvsql.UnitTests;

/// <summary>
/// csvsql's options as argparse parses them (<c>csvkit/utilities/csvsql.py</c> lines 25-98, CPython 3.14's
/// <c>argparse</c>) and <c>main</c> reads them (lines 104-117).
/// </summary>
[TestClass]
public sealed class CsvsqlOptionsTests
{
    private static CsvsqlOptions Parse(params string[] arguments) =>
        CsvsqlOptions.From(new CommonArguments(CsvsqlArguments.CreateParser(_ => null).Parse(arguments, new CsvkitToolEnvironment(_ => null, false, false, 0, File.OpenRead).ParserConsole).Values!));

    [TestMethod]
    public void From_NoArguments_TakesCsvkitsDefaults()
    {
        CsvsqlOptions options = Parse();

        CollectionAssert.AreEqual(new[] { "-" }, options.InputPaths.ToArray());
        Assert.IsNull(options.Dialect);
        Assert.IsNull(options.ConnectionString);
        Assert.IsEmpty(options.EngineOptions);
        Assert.IsNull(options.Queries);
        Assert.IsFalse(options.Insert);
        Assert.IsEmpty(options.Prefixes);
        Assert.IsNull(options.BeforeInsert);
        Assert.IsNull(options.AfterInsert);
        Assert.AreEqual(";", options.SqlDelimiter);
        Assert.IsNull(options.TableNames);
        Assert.IsFalse(options.NoConstraints);
        Assert.IsEmpty(options.UniqueConstraint);
        Assert.IsFalse(options.NoCreate);
        Assert.IsFalse(options.CreateIfNotExists);
        Assert.IsFalse(options.Overwrite);
        Assert.IsNull(options.DbSchema);
        Assert.AreEqual(new BigInteger(1024), options.SniffLimit);
        Assert.IsNull(options.ChunkSize);
        Assert.AreEqual(BigInteger.One, options.MinColLen);
        Assert.AreEqual(BigInteger.One, options.ColLenMultiplier);
        Assert.AreEqual(new CsvkitTypeArguments(NullValues: options.TypeArguments.NullValues), options.TypeArguments);
    }

    [TestMethod]
    public void From_EveryLongOption_SetsItsValue()
    {
        CsvsqlOptions options = Parse(
            "--dialect", "postgresql", "--db", "sqlite:///a.db", "--engine-option", "echo", "True", "--engine-option", "x", "1",
            "--query", "select 1", "--query", "select 2", "--insert", "--prefix", "OR IGNORE", "--prefix", "OR REPLACE",
            "--before-insert", "b", "--after-insert", "c", "--sql-delimiter", "|", "--tables", "t1,t2", "--no-constraints",
            "--unique-constraint", "a,b", "--no-create", "--create-if-not-exists", "--overwrite", "--db-schema", "s",
            "--snifflimit", "-1", "--no-inference", "--chunk-size", "10", "--min-col-len", "4", "--col-len-multiplier", "2",
            "one.csv", "two.csv");

        Assert.AreEqual("postgresql", options.Dialect);
        Assert.AreEqual("sqlite:///a.db", options.ConnectionString);
        CollectionAssert.AreEqual(new[] { KeyValuePair.Create("echo", "True"), KeyValuePair.Create("x", "1") }, options.EngineOptions.ToArray());
        CollectionAssert.AreEqual(new[] { "select 1", "select 2" }, options.Queries!.ToArray());
        Assert.IsTrue(options.Insert);
        CollectionAssert.AreEqual(new[] { "OR IGNORE", "OR REPLACE" }, options.Prefixes.ToArray());
        Assert.AreEqual("b", options.BeforeInsert);
        Assert.AreEqual("c", options.AfterInsert);
        Assert.AreEqual("|", options.SqlDelimiter);
        Assert.AreEqual("t1,t2", options.TableNames);
        Assert.IsTrue(options.NoConstraints);
        CollectionAssert.AreEqual(new[] { "a", "b" }, options.UniqueConstraint.ToArray());
        Assert.IsTrue(options.NoCreate);
        Assert.IsTrue(options.CreateIfNotExists);
        Assert.IsTrue(options.Overwrite);
        Assert.AreEqual("s", options.DbSchema);
        Assert.IsNull(options.SniffLimit);
        Assert.IsTrue(options.TypeArguments.NoInference);
        Assert.AreEqual(new BigInteger(10), options.ChunkSize);
        Assert.AreEqual(new BigInteger(4), options.MinColLen);
        Assert.AreEqual(new BigInteger(2), options.ColLenMultiplier);
        CollectionAssert.AreEqual(new[] { "one.csv", "two.csv" }, options.InputPaths.ToArray());
    }

    [TestMethod]
    public void From_ShortOptions_SetTheirValues()
    {
        CsvsqlOptions options = Parse("-i", "sqlite", "-y", "0", "-I");

        Assert.AreEqual("sqlite", options.Dialect);
        Assert.AreEqual(BigInteger.Zero, options.SniffLimit);
        Assert.IsTrue(options.TypeArguments.NoInference);
    }

    [TestMethod]
    public void From_UniquePrefixes_AreTheirOptions()
    {
        CsvsqlOptions options = Parse(
            "--dia", "mssql", "--engine", "a", "b", "--que", "q", "--ins", "--pre", "p", "--before", "b", "--after", "a",
            "--sql", "|", "--tabl", "t", "--no-con", "--uni", "u", "--no-cr", "--create", "--over", "--db-", "s",
            "--sniff", "5", "--no-inf", "--chunk", "3", "--min", "2", "--col-len", "4");

        Assert.AreEqual("mssql", options.Dialect);
        CollectionAssert.AreEqual(new[] { KeyValuePair.Create("a", "b") }, options.EngineOptions.ToArray());
        CollectionAssert.AreEqual(new[] { "q" }, options.Queries!.ToArray());
        Assert.IsTrue(options.Insert);
        CollectionAssert.AreEqual(new[] { "p" }, options.Prefixes.ToArray());
        Assert.AreEqual("b", options.BeforeInsert);
        Assert.AreEqual("a", options.AfterInsert);
        Assert.AreEqual("|", options.SqlDelimiter);
        Assert.AreEqual("t", options.TableNames);
        Assert.IsTrue(options.NoConstraints);
        CollectionAssert.AreEqual(new[] { "u" }, options.UniqueConstraint.ToArray());
        Assert.IsTrue(options.NoCreate);
        Assert.IsTrue(options.CreateIfNotExists);
        Assert.IsTrue(options.Overwrite);
        Assert.AreEqual("s", options.DbSchema);
        Assert.AreEqual(new BigInteger(5), options.SniffLimit);
        Assert.IsTrue(options.TypeArguments.NoInference);
        Assert.AreEqual(new BigInteger(3), options.ChunkSize);
        Assert.AreEqual(new BigInteger(2), options.MinColLen);
        Assert.AreEqual(new BigInteger(4), options.ColLenMultiplier);
    }

    [TestMethod]
    public void From_OptionsBeforeAndAfterTheFiles_AreAllRead()
    {
        CsvsqlOptions options = Parse("--tables", "x,y", "a.csv", "b.csv", "-", "--db=sqlite:///f.db", "--insert");

        CollectionAssert.AreEqual(new[] { "a.csv", "b.csv", "-" }, options.InputPaths.ToArray());
        Assert.AreEqual("x,y", options.TableNames);
        Assert.AreEqual("sqlite:///f.db", options.ConnectionString);
        Assert.IsTrue(options.Insert);
    }

    [TestMethod]
    public void From_QueryWithoutDb_ConnectsInMemoryAndInserts()
    {
        CsvsqlOptions options = Parse("--query", "select 1");

        // csvsql.py lines 114-117.
        Assert.AreEqual(CsvsqlArguments.InMemoryConnectionString, options.ConnectionString);
        Assert.IsTrue(options.Insert);
    }

    [TestMethod]
    public void From_QueryWithEmptyDb_ConnectsInMemory()
    {
        CsvsqlOptions options = Parse("--db", "", "--query", "");

        Assert.AreEqual("sqlite:///:memory:", options.ConnectionString);
        Assert.IsTrue(options.Insert);
    }

    [TestMethod]
    public void From_DbWithoutQueryOrInsert_DoesNotInsert()
    {
        CsvsqlOptions options = Parse("--db", "sqlite:///f.db");

        Assert.AreEqual("sqlite:///f.db", options.ConnectionString);
        Assert.IsFalse(options.Insert);
    }

    [TestMethod]
    public void From_TypeOptions_AreReadForGetColumnTypes()
    {
        CsvkitTypeArguments arguments = Parse("--blanks", "--null-value", "x", "y", "-L", "de_DE", "--no-leading-zeroes", "--date-format", "%d", "--datetime-format", "%H").TypeArguments;

        Assert.IsTrue(arguments.Blanks);
        CollectionAssert.AreEqual(new[] { "x", "y" }, arguments.NullValues!.ToArray());
        Assert.AreEqual("de_DE", arguments.Locale);
        Assert.IsTrue(arguments.NoLeadingZeroes);
        Assert.AreEqual("%d", arguments.DateFormat);
        Assert.AreEqual("%H", arguments.DatetimeFormat);
    }

    [TestMethod]
    public void From_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvsqlOptions.From(null!));
    }
}
