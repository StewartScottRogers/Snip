using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.UnitTests.Lexing;

/// <summary>Lexes SQL text for the lexing tests.</summary>
internal static class LexedTokens
{
    /// <summary>Lexes text that holds exactly one token and returns it.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <returns>The one token before <see cref="SqlTokenKind.EndOfInput"/>.</returns>
    internal static SqlToken Single(string sql)
    {
        IReadOnlyList<SqlToken> tokens = SqlLexer.Tokenize(sql);
        Assert.HasCount(2, tokens, $"Expected one token in [{sql}].");
        return tokens[0];
    }

    /// <summary>Lexes text and describes each token but the end as <c>Kind:Value</c>, joined by spaces.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <returns>The description.</returns>
    internal static string Describe(string sql) =>
        string.Join(' ', SqlLexer.Tokenize(sql).Where(token => token.Kind != SqlTokenKind.EndOfInput).Select(token => $"{token.Kind}:{token.Value}"));
}
