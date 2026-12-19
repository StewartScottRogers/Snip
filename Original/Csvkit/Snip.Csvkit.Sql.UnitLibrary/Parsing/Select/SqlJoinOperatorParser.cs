using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Select;

/// <summary>
/// Parses a join operator (sqlite.org <c>syntax/join-operator.html</c>): a comma, <c>JOIN</c>, or one to three words
/// before <c>JOIN</c>. The page draws only the usual spellings; what SQLite 3.50.4 accepts was observed for every
/// sequence of one to three of <c>NATURAL LEFT RIGHT FULL OUTER INNER CROSS</c> (798 queries, each also with an ON
/// clause). Each word adds to a set: NATURAL natural, LEFT left and outer, RIGHT right and outer, FULL left, right and
/// outer, OUTER outer, INNER inner, CROSS inner and cross. The set is refused when it holds both inner and outer, or
/// outer without left or right; then left and right make a full join, left a left join, right a right join, cross a
/// cross join, and anything else an inner join (so <c>LEFT RIGHT JOIN</c> is FULL and <c>CROSS NATURAL JOIN</c> is a
/// natural cross join). Any other word, or a refused set, is <c>unknown join type: &lt;the words as written&gt;</c>.
/// </summary>
internal static class SqlJoinOperatorParser
{
    private const int MaximumWords = 3;

    private static readonly Dictionary<string, JoinWords> Words = new(StringComparer.Ordinal)
    {
        ["NATURAL"] = JoinWords.Natural,
        ["LEFT"] = JoinWords.Left | JoinWords.Outer,
        ["RIGHT"] = JoinWords.Right | JoinWords.Outer,
        ["FULL"] = JoinWords.Left | JoinWords.Right | JoinWords.Outer,
        ["OUTER"] = JoinWords.Outer,
        ["INNER"] = JoinWords.Inner,
        ["CROSS"] = JoinWords.Inner | JoinWords.Cross,
    };

    [Flags]
    private enum JoinWords
    {
        None = 0,
        Natural = 1,
        Left = 2,
        Right = 4,
        Outer = 8,
        Inner = 16,
        Cross = 32,
        Unknown = 64,
    }

    /// <summary>Takes a join operator when one is at the cursor.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <param name="kind">The join's kind.</param>
    /// <param name="isNatural">True for a NATURAL join.</param>
    /// <returns>Whether a join operator was taken.</returns>
    /// <exception cref="SqlException">The words before JOIN are malformed or name no join SQLite knows.</exception>
    internal static bool TryParse(SqlTokenCursor cursor, out SqlJoinKind kind, out bool isNatural)
    {
        kind = SqlJoinKind.Inner;
        isNatural = false;
        if (cursor.TryTakeSymbol(","))
        {
            kind = SqlJoinKind.Comma;
            return true;
        }

        if (cursor.TryTakeKeyword("JOIN"))
        {
            return true;
        }

        if (!IsJoinWord(cursor.Current))
        {
            return false;
        }

        JoinWords words = TakeWords(cursor, out string written);
        isNatural = words.HasFlag(JoinWords.Natural);
        kind = KindOf(words) ?? throw new SqlException($"unknown join type: {written}");
        return true;
    }

    private static bool IsJoinWord(SqlToken token) => token.Kind == SqlTokenKind.Keyword && Words.ContainsKey(token.Value);

    /// <summary>Takes the words up to and including <c>JOIN</c>: the first a join word, then up to two names or strings.</summary>
    private static JoinWords TakeWords(SqlTokenCursor cursor, out string written)
    {
        List<string> texts = [];
        JoinWords words = JoinWords.None;
        do
        {
            if (texts.Count == MaximumWords || !(cursor.IsName || cursor.Current.Kind == SqlTokenKind.String))
            {
                throw cursor.SyntaxError();
            }

            SqlToken token = cursor.Advance();
            texts.Add(token.Text);
            words |= WordOf(token);
        }
        while (!cursor.TryTakeKeyword("JOIN"));

        written = string.Join(' ', texts);
        return words;
    }

    private static JoinWords WordOf(SqlToken token) =>
        token.Kind == SqlTokenKind.Keyword && Words.TryGetValue(token.Value, out JoinWords word) ? word : JoinWords.Unknown;

    private static SqlJoinKind? KindOf(JoinWords words)
    {
        if (IsRefused(words))
        {
            return null;
        }

        return SideKindOf(words) ?? (words.HasFlag(JoinWords.Cross) ? SqlJoinKind.Cross : SqlJoinKind.Inner);
    }

    private static bool IsRefused(JoinWords words)
    {
        bool hasSide = (words & (JoinWords.Left | JoinWords.Right)) != JoinWords.None;
        bool isOuter = words.HasFlag(JoinWords.Outer);
        return words.HasFlag(JoinWords.Unknown) || (isOuter && (words.HasFlag(JoinWords.Inner) || !hasSide));
    }

    private static SqlJoinKind? SideKindOf(JoinWords words) => (words.HasFlag(JoinWords.Left), words.HasFlag(JoinWords.Right)) switch
    {
        (true, true) => SqlJoinKind.Full,
        (true, false) => SqlJoinKind.Left,
        (false, true) => SqlJoinKind.Right,
        _ => null,
    };
}
