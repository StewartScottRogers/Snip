using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>The <c>isolation_level</c> values SQLAlchemy 2.1.10 takes for sqlite, as an engine option or an execution option.</summary>
internal static class IsolationLevels
{
    private static readonly string[] Supported = ["READ UNCOMMITTED", "SERIALIZABLE"];

    /// <summary>
    /// Checks a level (<c>engine/default.py</c> <c>_assert_and_set_isolation_level</c>). READ UNCOMMITTED and SERIALIZABLE
    /// are alike with one connection.
    /// </summary>
    /// <param name="value">The level, as <see cref="PythonLiteral.Evaluate"/> gave it.</param>
    /// <exception cref="PythonException"><c>ArgumentError</c>, <c>AttributeError</c> or <c>NotImplementedError</c>.</exception>
    internal static void Require(object? value)
    {
        if (value is not string text)
        {
            throw new PythonException("AttributeError", $"'{TypeNameOf(value)}' object has no attribute 'replace'");
        }

        string level = text.Replace('_', ' ').ToUpperInvariant();
        if (level == "AUTOCOMMIT")
        {
            throw new PythonException("NotImplementedError", "Snip does not support the isolation_level AUTOCOMMIT");
        }

        if (!Supported.Contains(level))
        {
            throw new PythonException(
                "ArgumentError",
                $"Invalid value {PythonStrings.Repr(level)} for isolation_level. Valid isolation levels for 'sqlite' are READ UNCOMMITTED, SERIALIZABLE, AUTOCOMMIT");
        }
    }

    private static string TypeNameOf(object? value) => value switch
    {
        null => "NoneType",
        bool => "bool",
        BigInteger => "int",
        _ => "float",
    };
}
