using System.Reflection;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Dialects;

/// <summary>Pins the dialect registry: dialects found by name, the default with none, and each dialect file registering itself.</summary>
[TestClass]
public sealed class SqlDialectRegistryTests
{
    /// <summary>
    /// A dialect is one file in <c>Dialects/&lt;Name&gt;/</c> adding a property to the partial
    /// <see cref="SqlDialectRegistry"/> through <c>Register</c>; the registry's own file names no dialect. Every such
    /// public <see cref="SqlDialect"/> property but <see cref="SqlDialectRegistry.Default"/> is found by
    /// <see cref="SqlDialectRegistry.Load"/> under its name and listed in <see cref="SqlDialectRegistry.Names"/>, so a
    /// dialect added as one new file is found without editing a central list.
    /// </summary>
    [TestMethod]
    public void Load_EveryDialectFile_IsFoundWithoutACentralList()
    {
        SqlDialect[] declared = [.. typeof(SqlDialectRegistry)
            .GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(property => property.PropertyType == typeof(SqlDialect) && property.Name != nameof(SqlDialectRegistry.Default))
            .Select(property => (SqlDialect)property.GetValue(null)!)];

        Assert.Contains(SqlDialectRegistry.Sqlite, declared);
        foreach (SqlDialect dialect in declared)
        {
            Assert.AreSame(dialect, SqlDialectRegistry.Load(dialect.Name));
        }

        CollectionAssert.AreEquivalent(declared.Select(dialect => dialect.Name).ToArray(), SqlDialectRegistry.Names.ToArray());
    }

    /// <summary>The names are listed in ordinal order, as csvsql's choices list SQLAlchemy's <c>dialects.__all__</c>.</summary>
    [TestMethod]
    public void Names_Registered_AreOrdinallySorted()
    {
        IReadOnlyList<string> names = SqlDialectRegistry.Names;

        CollectionAssert.AreEqual(names.Order(StringComparer.Ordinal).ToArray(), names.ToArray());
        CollectionAssert.Contains(names.ToArray(), "sqlite");
    }

    /// <summary>No dialect, or an empty one, is SQLAlchemy's <c>StrCompileDialect</c>, named <c>default</c> (agatesql/table.py lines 332-335).</summary>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public void Load_NoName_ReturnsDefault(string? name)
    {
        SqlDialect dialect = SqlDialectRegistry.Load(name);

        Assert.AreSame(SqlDialectRegistry.Default, dialect);
        Assert.AreEqual("default", dialect.Name);
        Assert.AreSame(GenericReservedWords.Words, dialect.Preparer.ReservedWords);
        Assert.DoesNotContain("default", SqlDialectRegistry.Names);
    }

    /// <summary>An unregistered name fails as <c>dialects.registry.load</c> does.</summary>
    [TestMethod]
    public void Load_UnknownName_ThrowsNoSuchModuleError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => SqlDialectRegistry.Load("SQLite"));

        Assert.AreEqual("NoSuchModuleError", error.TypeName);
        Assert.AreEqual("Can't load plugin: sqlalchemy.dialects:SQLite", error.Message);
    }
}
