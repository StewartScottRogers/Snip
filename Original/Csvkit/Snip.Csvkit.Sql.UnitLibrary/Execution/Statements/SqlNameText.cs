using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A name as SQLite writes it into a CREATE TABLE text it composes itself (observed from <c>CREATE TABLE ... AS SELECT</c>).</summary>
internal static class SqlNameText
{
    /// <summary>
    /// The name bare when it is ASCII letters, digits and underscores, starts with no digit and is no keyword; else in
    /// double quotes, a quote inside doubled.
    /// </summary>
    internal static string Of(string name) => IsBare(name) ? name : $"\"{name.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";

    private static bool IsBare(string name) =>
        name.Length > 0
        && !char.IsAsciiDigit(name[0])
        && name.All(character => char.IsAsciiLetterOrDigit(character) || character == '_')
        && !SqlKeywords.IsKeyword(name);
}
