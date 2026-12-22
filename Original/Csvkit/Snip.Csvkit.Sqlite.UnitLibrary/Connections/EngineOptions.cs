using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>
/// The <c>--engine-option</c> pairs, checked as SQLAlchemy 2.1.10's <c>create_engine</c> checks its keyword arguments for a
/// sqlite URL (<c>engine/create.py</c>). An option that tunes SQLAlchemy's pool, caches or SQL compiler changes nothing
/// here; one that would change what csvkit prints or stores, and that Snip lacks, is refused with <c>NotImplementedError</c>.
/// </summary>
internal sealed class EngineOptions
{
    private const string IsolationLevel = "isolation_level";

    // Checked on their own, or of no effect: parameters of SQLiteDialect, DefaultDialect, Pool, Engine and create_engine itself.
    private static readonly string[] Accepted =
    [
        "empty_in_strategy", "enable_from_linting", "future", "implicit_returning", "insertmanyvalues_page_size",
        IsolationLevel, "label_length", "logging_name", "max_identifier_length", "native_datetime", "pool_logging_name", "pool_pre_ping", "pool_recycle",
        "pool_size", "query_cache_size", "skip_autocommit_rollback", "supports_native_boolean", "use_insertmanyvalues",
    ];

    // The parameters QueuePool has and SingletonThreadPool, the pool of a database in memory, has not.
    private static readonly string[] OfQueuePool = ["max_overflow", "pool_timeout", "pool_use_lifo"];

    private static readonly string[] IsolationLevels = ["READ UNCOMMITTED", "SERIALIZABLE"];

    private static readonly string[] SupportedOnlyWhenOff = ["echo", "echo_pool", "hide_parameters", "server_side_cursors"];

    private static readonly string[] NotSupported =
    [
        "_coerce_config", "_initialize", "_is_async", "compiler_linting", "connect_args", "creator", "dbapi",
        "execution_options", "json_deserializer", "json_serializer", "module", "paramstyle", "plugins", "pool",
        "pool_events", "pool_reset_on_return", "poolclass", "strategy",
    ];

    private readonly OrderedDictionary<string, object?> values = [];

    private EngineOptions()
    {
    }

    /// <summary>csvkit's <c>parse_list</c>: of a name given twice, the last value.</summary>
    /// <exception cref="PythonException"><c>SyntaxError</c>, for a value that is no expression.</exception>
    internal static EngineOptions Parse(IEnumerable<KeyValuePair<string, string>> pairs)
    {
        EngineOptions options = new();
        foreach ((string name, string value) in pairs)
        {
            options.values[name] = PythonLiteral.Evaluate(value);
        }

        return options;
    }

    /// <summary>Checks every option but the isolation level's value, which SQLAlchemy looks at once it is connected.</summary>
    /// <param name="usesQueuePool">Whether SQLAlchemy's pool for the URL is a <c>QueuePool</c>, not a <c>SingletonThreadPool</c>.</param>
    /// <exception cref="PythonException"><c>TypeError</c>, <c>ArgumentError</c> or <c>NotImplementedError</c>.</exception>
    internal void RequireSupported(bool usesQueuePool)
    {
        RequireNoneNotSupported();
        if (!PythonLiteral.IsTrue(values.GetValueOrDefault("future", true)))
        {
            throw new PythonException("ArgumentError", "The 'future' parameter passed to create_engine() may only be set to True.");
        }

        string[] unknown = [.. values.Keys.Where(name => !IsParameter(name, usesQueuePool)).Select(name => $"'{name}'")];
        if (unknown.Length > 0)
        {
            string pool = usesQueuePool ? "QueuePool" : "SingletonThreadPool";
            throw new PythonException(
                "TypeError",
                $"Invalid argument(s) {string.Join(',', unknown)} sent to create_engine(), using configuration "
                + $"SQLiteDialect_pysqlite/{pool}/Engine.  Please check that the keyword arguments are appropriate for this "
                + "combination of components.");
        }
    }

    /// <summary>
    /// Checks <c>isolation_level</c> (<c>engine/default.py</c> <c>_assert_and_set_isolation_level</c>). READ UNCOMMITTED and
    /// SERIALIZABLE are alike with one connection.
    /// </summary>
    /// <exception cref="PythonException"><c>ArgumentError</c>, <c>AttributeError</c> or <c>NotImplementedError</c>.</exception>
    internal void RequireIsolationLevel()
    {
        object? value = values.GetValueOrDefault(IsolationLevel);
        if (value is null)
        {
            return;
        }

        if (value is not string text)
        {
            throw new PythonException("AttributeError", $"'{TypeNameOf(value)}' object has no attribute 'replace'");
        }

        string level = text.Replace('_', ' ').ToUpperInvariant();
        if (level == "AUTOCOMMIT")
        {
            throw new PythonException("NotImplementedError", "Snip does not support the isolation_level AUTOCOMMIT");
        }

        if (!IsolationLevels.Contains(level))
        {
            throw new PythonException(
                "ArgumentError",
                $"Invalid value {PythonStrings.Repr(level)} for isolation_level. Valid isolation levels for 'sqlite' are READ UNCOMMITTED, SERIALIZABLE, AUTOCOMMIT");
        }
    }

    private void RequireNoneNotSupported()
    {
        foreach ((string name, object? value) in values)
        {
            if (NotSupported.Contains(name) || (SupportedOnlyWhenOff.Contains(name) && PythonLiteral.IsTrue(value)))
            {
                throw new PythonException("NotImplementedError", $"Snip does not support the engine option {PythonStrings.Repr(name)}");
            }
        }
    }

    private static string TypeNameOf(object value) => value switch
    {
        bool => "bool",
        BigInteger => "int",
        _ => "float",
    };

    private static bool IsParameter(string name, bool usesQueuePool) =>
        Accepted.Contains(name) || SupportedOnlyWhenOff.Contains(name) || (usesQueuePool && OfQueuePool.Contains(name));
}
