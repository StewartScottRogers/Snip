using System.Globalization;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A name from a database file in a message that is Snip's own, not SQLite's.</summary>
internal static class SqlPrintableName
{
    /// <summary>The name with each control character as <c>\u001B</c>, so that an untrusted file sends no commands to a terminal.</summary>
    internal static string Of(string name) =>
        string.Concat(name.Select(character => char.IsControl(character) ? string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:X4}") : character.ToString()));
}
