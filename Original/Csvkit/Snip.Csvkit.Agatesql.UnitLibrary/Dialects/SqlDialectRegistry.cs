using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agatesql.Dialects;

/// <summary>
/// SQLAlchemy's dialect registry (<c>sqlalchemy.dialects.registry</c>) as agate-sql's
/// <c>to_sql_create_statement</c> uses it (table.py lines 332-335). The registry names no dialect itself: each dialect
/// is one file in <c>Dialects/&lt;Name&gt;/</c>, a part of this partial class whose property registers it through
/// <see cref="Register"/> when the class is first used, so adding a dialect edits no central list.
/// </summary>
public static partial class SqlDialectRegistry
{
    /// <summary>
    /// Read by every lookup, so the first lookup runs the type initializer, and with it every part's registering
    /// property, before the dictionary is read.
    /// </summary>
    private static readonly Dictionary<string, SqlDialect> RegisteredByName = RegisteredDialects.ByName;

    /// <summary>Gets the names of the registered dialects, in ordinal order.</summary>
    public static IReadOnlyList<string> Names => [.. RegisteredByName.Keys.Order(StringComparer.Ordinal)];

    /// <summary>
    /// Ports lines 332-335: an empty or absent name compiles with SQLAlchemy's default string dialect
    /// (<see cref="Default"/>); any other name loads its registered dialect (<c>dialects.registry.load(dialect)()</c>).
    /// </summary>
    /// <param name="name">The <c>--dialect</c> value, or <see langword="null"/>.</param>
    /// <returns>The dialect.</returns>
    /// <exception cref="PythonException"><c>NoSuchModuleError</c> for a name no dialect registered.</exception>
    public static SqlDialect Load(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return Default;
        }

        return RegisteredByName.TryGetValue(name, out SqlDialect? dialect)
            ? dialect
            : throw new PythonException("NoSuchModuleError", $"Can't load plugin: sqlalchemy.dialects:{name}");
    }

    /// <summary>Adds a dialect under its name; each dialect file's property calls it.</summary>
    private static SqlDialect Register(SqlDialect dialect)
    {
        RegisteredDialects.ByName.Add(dialect.Name, dialect);
        return dialect;
    }

    /// <summary>Holds the dictionary apart, so it exists before any part's property registers, whatever order the parts' initializers run in.</summary>
    private static class RegisteredDialects
    {
        /// <summary>The registered dialects by name.</summary>
        internal static readonly Dictionary<string, SqlDialect> ByName = new(StringComparer.Ordinal);
    }
}
