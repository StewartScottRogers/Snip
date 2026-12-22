using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// Refuses SQL text whose expressions nest too deeply. The Sql library's parser and evaluator recurse once per level of an
/// expression and have no limit of their own (SQLite's is a depth of 1000, <c>limits.html</c> 5), so a crafted schema
/// could otherwise exhaust the thread's stack, which ends the process.
/// </summary>
internal static class SqlNesting
{
    /// <summary>
    /// The most that may build on one another, each token counting one but a parenthesis pair, which costs the parser
    /// the most stack, two. Nested NOTs, parentheses, calls and subqueries counting 500 were measured to fit the 1 MB stack
    /// of a Windows main thread in a Debug build; 700 NOTs did not (2026-12-21).
    /// </summary>
    internal const int Deepest = 400;

    /// <summary>
    /// Checks the text. An expression cannot be deeper than the tokens it is made of, less those in other items of a
    /// comma-separated list, so this counts them: a comma goes back to its list's start, and a closing parenthesis carries
    /// on from the longest item inside.
    /// </summary>
    /// <exception cref="SqlException">The text nests too deeply, or holds an unrecognized token.</exception>
    internal static void RequireShallow(string sql)
    {
        Stack<(int Start, int Longest)> lists = new([(0, 0)]);
        int depth = 0;
        foreach (SqlToken token in SqlLexer.Tokenize(sql))
        {
            depth = DepthAfter(token.Text, depth + CostOf(token.Text), lists);
            if (depth > Deepest)
            {
                throw new SqlException($"an expression nests too deeply (more than {Deepest} tokens)");
            }
        }
    }

    private static int CostOf(string token) => token switch
    {
        "(" => 2,
        ")" => 0,
        _ => 1,
    };

    private static int DepthAfter(string token, int depth, Stack<(int Start, int Longest)> lists)
    {
        switch (token)
        {
            case "(":
                lists.Push((depth, depth));
                return depth;
            case ",":
                (int start, int longest) = lists.Pop();
                lists.Push((start, Math.Max(longest, depth)));
                return start;

            // The statement's own list is never closed, so an unmatched parenthesis is left for the parser to refuse.
            case ")" when lists.Count > 1:
                return Math.Max(depth, lists.Pop().Longest);
            default:
                return depth;
        }
    }
}
